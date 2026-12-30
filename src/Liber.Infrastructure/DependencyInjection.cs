using Liber.Application.Auth;
using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Collections;
using Liber.Application.Common;
using Liber.Application.Emails;
using Liber.Application.Favorites;
using Liber.Application.Files;
using Liber.Application.Follows;
using Liber.Application.Notifications;
using Liber.Application.Reading;
using Liber.Application.Recommendations;
using Liber.Application.Reports;
using Liber.Application.Requests;
using Liber.Application.Reviews;
using Liber.Application.Statistics;
using Liber.Application.Users;
using Liber.Domain.Users;
using Liber.Infrastructure.Emails;
using Liber.Infrastructure.Files;
using Liber.Infrastructure.Persistence;
using Liber.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, string programPath)
    {
        services.AddDbContext<LiberDbContext>((provider, options) => options.UseSqlServer(
                provider.GetRequiredService<IConfiguration>().GetConnectionString("Default"))
            // Authors and categories that still have books cannot be deleted, so the filters never hide a required end.
            .ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = string.Empty;
                options.Password.RequiredLength = ValidationRules.MinPasswordLength;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireDigit = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<LiberDbContext>()
            .AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));

        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Section).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<SmtpOptions>().BindConfiguration(SmtpOptions.Section);
        services.AddOptions<ClientOptions>().BindConfiguration(ClientOptions.Section);

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IAuthorRepository, AuthorRepository>();
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<IReadingRepository, ReadingRepository>();
        services.AddScoped<IMarkRepository, MarkRepository>();
        services.AddScoped<IRecommendationRepository, RecommendationRepository>();
        services.AddScoped<ICollectionRepository, CollectionRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IFollowRepository, FollowRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IBookRequestRepository, BookRequestRepository>();
        services.AddScoped<IStatisticsRepository, StatisticsRepository>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();
        services.AddSingleton<IPdfInspector>(provider =>
            ActivatorUtilities.CreateInstance<IsolatedPdfInspector>(provider, programPath));

        if (string.IsNullOrWhiteSpace(configuration["Smtp:Host"])) services.AddSingleton<IEmailSender, FileEmailSender>();
        else services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailQueue>(provider => provider.GetRequiredService<EmailQueue>());
        services.AddHostedService<EmailWorker>();

        return services;
    }
}
