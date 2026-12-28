using FluentValidation;
using Liber.Application.Auth;
using Liber.Application.Profile;
using Liber.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        return services;
    }
}
