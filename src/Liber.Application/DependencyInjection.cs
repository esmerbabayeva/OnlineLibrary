using FluentValidation;
using Liber.Application.Auth;
using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Collections;
using Liber.Application.Favorites;
using Liber.Application.Files;
using Liber.Application.Follows;
using Liber.Application.Images;
using Liber.Application.Notifications;
using Liber.Application.Profile;
using Liber.Application.Reading;
using Liber.Application.Recommendations;
using Liber.Application.Reports;
using Liber.Application.Requests;
using Liber.Application.Reviews;
using Liber.Application.Statistics;
using Liber.Application.Uploads;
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
        services.AddScoped<IImageStore, ImageStore>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IAuthorService, AuthorService>();
        services.AddScoped<IBookCatalogService, BookCatalogService>();
        services.AddScoped<IBookManagementService, BookManagementService>();
        services.AddScoped<IBookFileService, BookFileService>();
        services.AddScoped<IAuthorSuggestions, AuthorSuggestions>();
        services.AddScoped<IPdfStore, PdfStore>();
        services.AddScoped<IUploadService, UploadService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<IReadingService, ReadingService>();
        services.AddScoped<IMarkService, MarkService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<ICollectionService, CollectionService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IFollowService, FollowService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationMailer, NotificationMailer>();
        services.AddScoped<IBookRequestService, BookRequestService>();
        services.AddScoped<IStatisticsService, StatisticsService>();
        return services;
    }
}
