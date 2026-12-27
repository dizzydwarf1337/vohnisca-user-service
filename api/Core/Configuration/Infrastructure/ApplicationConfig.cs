using api.Core.Workers;
using Application.Core.Notifications;

namespace api.Core.Configuration.Infrastructure;

public static class ApplicationConfig
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Off unless it says true: unset in docker-compose, the variable comes as an empty string.
        services.AddSingleton(new NotificationMail(bool.TryParse(configuration["NOTIFICATION_MAIL_ENABLED"], out var enabled) && enabled));
        // When it is asked for: dotnet ef builds the host without the secret.
        services.AddSingleton(_ => new UnsubscribeKeys(configuration["Jwt:Secret"]!));
        services.AddHostedService<NotificationWorker>();
        return services;
    }
}