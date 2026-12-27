using Amazon.Runtime;
using Amazon.S3;
using Application.Commands.User.Users.CreateUserData;
using api.Core.Startup;
using Application.Consumers.Campaigns.MemberChanged;
using Application.Consumers.Notifications.NotificationRequested;
using Application.Consumers.Sessions.SessionPlayed;
using Application.Consumers.Sessions.TableLive;
using Application.Consumers.Users.UserCreated;
using Application.Consumers.Users.UserDeleted;
using Application.Consumers.Users.UserEmailChanged;
using Application.Core.Mediatr.Behaviors;
using Application.Core.Schedule;
using Application.Events;
using Application.Interfaces.Campaigns;
using Application.Interfaces.Notifications;
using Application.Interfaces.Storage;
using Application.Jobs;
using FluentValidation;
using MassTransit;
using MediatR;
using Persistence.Clients;
using Persistence.Database;
using Persistence.Jobs;
using Persistence.Notifications;
using Persistence.Storage;

namespace api.Core.Configuration.Infrastructure;

public static class InfrastructureConfig
{
    // A message whose handling failed for a passing reason (OrRedeliverAsync) is handled again, further apart each time;
    // then it goes to the queue's _error queue rather than being dropped.
    private static readonly int[] RedeliveryMilliseconds = [200, 1000, 5000, 15000, 30000];

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<UserCreatedConsumer>(Redelivered);
            x.AddConsumer<UserEmailChangedConsumer>(Redelivered);
            x.AddConsumer<UserDeletedConsumer>(Redelivered);
            x.AddConsumer<SessionPlayedConsumer>(Redelivered);
            x.AddConsumer<TableLiveConsumer>(Redelivered);
            x.AddConsumer<CampaignMemberChangedConsumer>(Redelivered);
            x.AddConsumer<NotificationRequestedConsumer>(Redelivered);
            // What a handler publishes goes out with its SaveChanges, or not at all: publish first, then save.
            x.AddEntityFrameworkOutbox<VohniscaDbContext>(o =>
            {
                o.UsePostgres();
                o.UseBusOutbox();
            });
            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.UseRawJsonDeserializer();
                cfg.Host(configuration["RabbitMq:Host"] ?? "rabbitmq", configuration.GetValue<ushort?>("RabbitMq:Port") ?? 5672, "/", h =>
                {
                    h.Username(configuration["RabbitMq:Username"] ?? "guest");
                    h.Password(configuration["RabbitMq:Password"] ?? "guest");
                });
                // The queue is there from the first request, whether or not the session service ever ran.
                cfg.Publish<SessionResultsRequestedEvent>(p => p.BindQueue("session-results-requested", "session-service-results-requested"));
                cfg.ReceiveEndpoint("user-service-user-created", e => e.ConfigureConsumer<UserCreatedConsumer>(context));
                cfg.ReceiveEndpoint("user-service-user-email-changed", e => e.ConfigureConsumer<UserEmailChangedConsumer>(context));
                cfg.ReceiveEndpoint("user-service-user-deleted", e => e.ConfigureConsumer<UserDeletedConsumer>(context));
                cfg.ReceiveEndpoint("user-service-notification-requested", e => e.ConfigureConsumer<NotificationRequestedConsumer>(context));
                // One at a time too: two versions of one membership are never written together.
                cfg.ReceiveEndpoint("user-service-campaign-members", e =>
                {
                    e.PrefetchCount = 1;
                    e.ConcurrentMessageLimit = 1;
                    e.ConfigureConsumer<CampaignMemberChangedConsumer>(context);
                });
                // One at a time: a table's last word and the word that it lives are of the same rows.
                cfg.ReceiveEndpoint("user-service-sessions", e =>
                {
                    e.PrefetchCount = 1;
                    e.ConcurrentMessageLimit = 1;
                    e.ConfigureConsumer<SessionPlayedConsumer>(context);
                    e.ConfigureConsumer<TableLiveConsumer>(context);
                });
            });
        });
        services.AddHostedService<PlayedHistoryRequest>();

        services.AddSchedule();
        // The calendar waits for it: a slow campaign service is as good as none.
        services.AddHttpClient<ICampaigns, CampaignClient>(http => http.Timeout = TimeSpan.FromSeconds(4));
        services.AddSingleton<JobRunner>();
        services.AddHostedService<JobsService>();

        services.AddScoped<INotificationInbox, NotificationInbox>();

        services.AddMediatR(cfg => { cfg.RegisterServicesFromAssembly(typeof(CreateUserDataCommand).Assembly); });

        services.AddSingleton<R2StorageConfig>(_ => new R2StorageConfig
        {
            AccountId = Environment.GetEnvironmentVariable("R2_ACCOUNT_ID")!,
            AccessKeyId = Environment.GetEnvironmentVariable("R2_ACCESS_KEY_ID")!,
            SecretAccessKey = Environment.GetEnvironmentVariable("R2_SECRET_ACCESS_KEY")!,
            BucketName = Environment.GetEnvironmentVariable("R2_BUCKET_NAME")!,
            PublicBaseUrl = Environment.GetEnvironmentVariable("R2_PUBLIC_BASE_URL")!,
        });

        services.AddSingleton<IAmazonS3>(sp =>
        {
            var cfg = sp.GetRequiredService<R2StorageConfig>();
            return new AmazonS3Client(
                cfg.AccessKeyId,
                cfg.SecretAccessKey,
                new AmazonS3Config
                {
                    ServiceURL = cfg.Endpoint,
                    ForcePathStyle = true,
                    RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                    ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
                }
            );
        });

        services.AddScoped<IBlobStorage, CloudflareR2BlobStorage>();

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ExceptionBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(UserAuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AdminAuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        services.AddValidatorsFromAssembly(typeof(CreateUserDataCommandValidator).Assembly);

        services.AddLogging();
        return services;

        static void Redelivered<T>(IConsumerConfigurator<T> consumer) where T : class
            => consumer.UseMessageRetry(r => r.Intervals(RedeliveryMilliseconds));
    }
}