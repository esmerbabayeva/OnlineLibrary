using System.Globalization;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Liber.Api.Common;
using Liber.Api.OpenApi;
using Liber.Application.Auth;
using Liber.Domain.Users;
using Liber.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Liber.Api;

public static class ApiServices
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddControllers(options =>
            {
                options.Filters.Add<ValidationFilter>();
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            })
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = _ => ProblemResults.InvalidRequest())
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemResults.Customize);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddSingleton<RefreshTokenCookie>();
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer<BearerSecurityTransformer>();
            options.AddOperationTransformer<BearerSecurityTransformer>();
        });

        services.AddJwtAuthentication();
        services.AddRateLimits();
        return services;
    }

    private static void AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = TokenService.CreateKey(jwt.Value.Key),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = LiberClaims.UserId,
                    RoleClaimType = LiberClaims.Role
                };
                bearer.Events = new JwtBearerEvents { OnTokenValidated = RejectStaleSessionAsync };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.Management, policy => policy.RequireRole(Roles.Manager, Roles.Admin))
            .AddPolicy(Policies.Administration, policy => policy.RequireRole(Roles.Admin));
    }

    // Blocking a user or changing a role or password invalidates access tokens that were already issued.
    private static async Task RejectStaleSessionAsync(TokenValidatedContext context)
    {
        var sessions = context.HttpContext.RequestServices.GetRequiredService<ISessionService>();
        var isValid = Guid.TryParse(context.Principal!.FindFirst(LiberClaims.UserId)?.Value, out var userId)
            && context.Principal.FindFirst(LiberClaims.Stamp)?.Value is { } stamp
            && await sessions.IsAccessTokenValidAsync(userId, stamp);
        if (!isValid) context.Fail("Session is no longer valid");
    }

    private static void AddRateLimits(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = (rejected, _) =>
        {
            if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                rejected.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return ValueTask.CompletedTask;
        };
        options.AddPolicy(RateLimits.Auth, context => Limit(context, Address(context), "RateLimits:AuthPerMinute", 10));
        options.AddPolicy(RateLimits.Uploads, context => Limit(context, Address(context), "RateLimits:UploadsPerMinute", 10));
        options.AddPolicy(RateLimits.Reviews, context => Limit(context, Reader(context), "RateLimits:ReviewsPerMinute", 10));
        options.AddPolicy(RateLimits.Reports, context => Limit(context, Reader(context), "RateLimits:ReportsPerMinute", 5));
        options.AddPolicy(RateLimits.Requests, context => Limit(context, Reader(context), "RateLimits:RequestsPerMinute", 5));
        options.AddPolicy(RateLimits.PasswordChanges, context =>
            Limit(context, Reader(context), "RateLimits:PasswordChangesPerQuarterHour", 5, minutes: 15));
    });

    private static string Address(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>Readers in one library or school share an address, so signed-in readers are counted one by one.</summary>
    private static string Reader(HttpContext context) => context.User.FindFirst(LiberClaims.UserId)?.Value ?? Address(context);

    private static RateLimitPartition<string> Limit(HttpContext context, string key, string setting, int fallback, int minutes = 1) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>().GetValue(setting, fallback),
            Window = TimeSpan.FromMinutes(minutes)
        });
}
