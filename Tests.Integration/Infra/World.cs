using System.Security.Claims;
using Application.Commands.User.Users.CreateUserData;
using Application.Consumers.Notifications.NotificationRequested;
using Application.Core.Mediatr.Behaviors;
using Application.Core.Notifications;
using Application.Core.Schedule;
using Application.Interfaces.Campaigns;
using Application.Interfaces.Data;
using Application.Interfaces.Notifications;
using Application.Interfaces.Realtime;
using Application.Interfaces.Storage;
using Application.Queries.User.Chats;
using Application.Queries.User.Notifications.GetNotifications;
using Domain.Common;
using FluentValidation;
using LanguageExt;
using LanguageExt.Common;
using MassTransit;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Persistence.Database;
using Persistence.Jobs;
using Persistence.Notifications;
using Testcontainers.PostgreSql;
using Unit = LanguageExt.Unit;

namespace Tests.Integration.Infra;

/// <summary>
/// The service without its wire: every request goes through the behaviors to a real PostgreSQL that the migrations made.
/// VOHNISCA_TEST_POSTGRES (a connection string without a database) names a server that is there; without it a container is started.
/// </summary>
public sealed class World : IAsyncLifetime, IUserNotifier, IBlobStorage, ICampaigns
{
    private static readonly Lazy<Task<string>> Server = new(async () =>
    {
        if (Environment.GetEnvironmentVariable("VOHNISCA_TEST_POSTGRES") is { Length: > 0 } there) return there;
        var container = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await container.StartAsync();
        return container.GetConnectionString();
    });

    private ServiceProvider _services = null!;
    private string _database = null!;

    public List<object> Published { get; } = [];
    public List<(Guid User, string What)> Told { get; } = [];

    public async Task InitializeAsync()
    {
        _database = new NpgsqlConnectionStringBuilder(await Server.Value) { Database = $"vohnisca_test_users_{Guid.NewGuid():N}" }.ConnectionString;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<VohniscaDbContext>(o => o.UseNpgsql(_database, n => n.EnableRetryOnFailure()));
        services.AddScoped<IUserData>(sp => sp.GetRequiredService<VohniscaDbContext>());
        services.AddMediatR(c => c.RegisterServicesFromAssembly(typeof(CreateUserDataCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(CreateUserDataCommand).Assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ExceptionBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(UserAuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AdminAuthorizationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor());
        services.AddSingleton<IUserNotifier>(this);
        services.AddSingleton<IBlobStorage>(this);
        services.AddSingleton<IPublishEndpoint>(Recorder.Of(Published));
        services.AddSingleton<TimeProvider>(Time);
        services.AddSchedule();
        services.AddSingleton<ICampaigns>(this);
        services.AddSingleton<JobRunner>();
        services.AddScoped<INotificationInbox, NotificationInbox>();
        services.AddSingleton(new NotificationMail(true));
        services.AddSingleton(Keys);
        services.AddScoped<NotificationRequestedConsumer>();
        _services = services.BuildServiceProvider();
        await Data(d => ((VohniscaDbContext)d).Database.MigrateAsync());
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var server = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(_database) { Database = "postgres", Pooling = false }.ConnectionString);
        await server.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{new NpgsqlConnectionStringBuilder(_database).Database}\" WITH (FORCE)", server);
        await drop.ExecuteNonQueryAsync();
    }

    // As the one signed in, with a role if any.
    public async Task<Either<Error, T>> Send<T>(Guid? user, IRequest<Either<Error, T>> request, string role = "user")
    {
        await using var scope = _services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext
        {
            User = user is { } id
                ? new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Role, role)], "test"))
                : new ClaimsPrincipal(),
        };
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext!.Request.Headers.Authorization = $"Bearer {user}";
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request);
    }

    public async Task<T> Ok<T>(Guid? user, IRequest<Either<Error, T>> request)
        => (await Send(user, request)).Match(r => r, e => throw new Xunit.Sdk.XunitException($"Refused: {e.Message} ({(e as DomainError)?.ErrorCode})"));

    // The code it is refused with.
    public async Task<string?> No<T>(Guid? user, IRequest<Either<Error, T>> request, string role = "user")
        => (await Send(user, request, role)).Match(_ => null!, e => (e as DomainError)?.ErrorCode ?? e.Message);

    public async Task<T> Data<T>(Func<IUserData, Task<T>> read)
    {
        await using var scope = _services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<IUserData>());
    }

    public Task Data(Func<IUserData, Task> write) => Data(async d => { await write(d); return true; });

    public async Task<Guid> User(string name)
    {
        var id = Guid.NewGuid();
        await Ok(null, new CreateUserDataCommand { IsSystemRequest = true, UserId = id, UserName = name, UserMail = $"{id:N}@example.com" });
        return id;
    }

    public Task Seen(Guid user, DateTime at)
        => Data(d => d.Users.Where(u => u.Id == user).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSeenAt, at)));

    // ---- The schedule's clock and its jobs ----

    public Clock Time { get; } = new();

    public sealed class Clock : TimeProvider
    {
        public DateTime Now { get; set; } = new(2027, 1, 4, 12, 0, 0, DateTimeKind.Utc);
        public override DateTimeOffset GetUtcNow() => new(Now);
    }

    public Task<int> RunJobs() => _services.GetRequiredService<JobRunner>().RunDue(default);
    public Task PrepareJobs() => _services.GetRequiredService<JobRunner>().Prepare(default);

    // ---- The news of the campaigns ----

    public UnsubscribeKeys Keys { get; } = new("secret");

    // What the open pages were told, whole.
    public List<(Guid User, GetNotificationsQuery.Item Item)> Shown { get; } = [];

    // As the bus brings it, with no behavior between.
    public async Task Receive(NotificationRequestedEvent message)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<NotificationRequestedConsumer>().Consume(Brought.With(message));
    }

    public async Task<T> Inbox<T>(Func<INotificationInbox, Task<T>> act)
    {
        await using var scope = _services.CreateAsyncScope();
        return await act(scope.ServiceProvider.GetRequiredService<INotificationInbox>());
    }

    public class Brought : System.Reflection.DispatchProxy
    {
        private NotificationRequestedEvent _message = null!;

        public static ConsumeContext<NotificationRequestedEvent> With(NotificationRequestedEvent message)
        {
            var context = Create<ConsumeContext<NotificationRequestedEvent>, Brought>();
            ((Brought)(object)context)._message = message;
            return context;
        }

        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args) => method!.Name switch
        {
            "get_Message" => _message,
            "get_CancellationToken" => CancellationToken.None,
            _ => throw new NotSupportedException(method.Name),
        };
    }

    // ---- The campaign service ----

    public Dictionary<Guid, (string Title, List<ICampaigns.Member> Members, long Version)> Campaigns { get; } = [];
    public bool CampaignsAway { get; set; }
    public int CampaignsAsked { get; private set; }

    // The user is the token (Send).
    public Task<IReadOnlyList<ICampaigns.Campaign>?> Mine(string token, CancellationToken ct)
    {
        CampaignsAsked++;
        return Task.FromResult<IReadOnlyList<ICampaigns.Campaign>?>(CampaignsAway ? null
            : Campaigns.Where(c => c.Value.Members.Any(m => m.UserId == Guid.Parse(token)))
                .Select(c => new ICampaigns.Campaign(c.Key, c.Value.Title, c.Value.Members.Select(m => m with { Permissions = null }).ToList())).ToList());
    }

    public Task<ICampaigns.Membership?> MembershipOf(Guid campaignId, string token, CancellationToken ct)
        => Task.FromResult(CampaignsAway || !Campaigns.TryGetValue(campaignId, out var c) ? null : new ICampaigns.Membership(campaignId, c.Version, c.Members));

    // ---- What goes out ----

    public Task Notified(Guid userId, GetNotificationsQuery.Item notification)
    {
        lock (Shown) Shown.Add((userId, notification));
        return Tell(userId, $"notified {notification.Kind}");
    }
    public Task MessageReceived(Guid userId, ChatMessage message) => Tell(userId, $"message {message.Content}");
    public Task MessageDeleted(Guid userId, Guid chatId, Guid messageId) => Tell(userId, "message deleted");
    public Task ChatRead(Guid userId, Guid chatId, Guid by) => Tell(userId, "chat read");
    public async Task FriendsChanged(params Guid[] userIds) { foreach (var id in userIds) await Tell(id, "friends"); }
    public async Task ScheduleChanged(IReadOnlyCollection<Guid> userIds) { foreach (var id in userIds) await Tell(id, "schedule"); }
    private Task Tell(Guid user, string what) { lock (Told) Told.Add((user, what)); return Task.CompletedTask; }

    public List<string> Deleted { get; } = [];
    public Task<Either<Error, Uri>> SaveFileAsync(BlobUploadRequest request, CancellationToken cancellationToken)
        => Task.FromResult<Either<Error, Uri>>(new Uri($"https://images.example/{request.Key}"));
    public Task<Either<Error, Unit>> DeleteFileAsync(string fileName, CancellationToken cancellationToken)
    {
        Deleted.Add(fileName);
        return Task.FromResult<Either<Error, Unit>>(Unit.Default);
    }

    public class Recorder : System.Reflection.DispatchProxy
    {
        private List<object> _published = null!;

        public static IPublishEndpoint Of(List<object> published)
        {
            var proxy = Create<IPublishEndpoint, Recorder>();
            ((Recorder)(object)proxy)._published = published;
            return proxy;
        }

        protected override object? Invoke(System.Reflection.MethodInfo? method, object?[]? args)
        {
            if (method!.Name != nameof(IPublishEndpoint.Publish)) throw new NotSupportedException(method.Name);
            _published.Add(args![0]!);
            return Task.CompletedTask;
        }
    }
}
