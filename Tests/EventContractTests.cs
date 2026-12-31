using Application.Events;
using MassTransit;

namespace Tests;

// What the other services know our events by: the exchange, and the type the message carries. MassTransit passes over a message of a type
// it doesn't expect without a word, so neither may follow the name of a record or of its namespace.
public class EventContractTests
{
    public static TheoryData<object, string> Events => new()
    {
        { new FriendAddedEvent(Guid.NewGuid(), Guid.NewGuid()), "friend-added" },
        { new FriendRemovedEvent(Guid.NewGuid(), Guid.NewGuid()), "friend-removed" },
        { new UserProfileDataChangedEvent(Guid.NewGuid(), "Lira", "p.webp", true), "user-profile-data-changed" },
    };

    [Theory, MemberData(nameof(Events))]
    public async Task AnEvent_GoesToItsExchange_UnderANameOfItsOwn(object sent, string name)
    {
        var bus = Bus.Factory.CreateUsingInMemory(_ => { });
        var seen = new Seen();
        bus.ConnectPublishObserver(seen);
        await bus.StartAsync();
        try
        {
            await bus.Publish(sent);
        }
        finally
        {
            await bus.StopAsync();
        }
        Assert.Equal(name, seen.Exchange);
        Assert.Equal([$"urn:message:vohnisca:{name}"], seen.Types);
    }

    private sealed class Seen : IPublishObserver
    {
        public string? Exchange { get; private set; }
        public string[] Types { get; private set; } = [];

        public Task PostPublish<T>(PublishContext<T> context) where T : class
        {
            Exchange = context.DestinationAddress?.AbsolutePath.Trim('/');
            Types = context.SupportedMessageTypes.ToArray();
            return Task.CompletedTask;
        }

        public Task PrePublish<T>(PublishContext<T> context) where T : class => Task.CompletedTask;
        public Task PublishFault<T>(PublishContext<T> context, Exception exception) where T : class => Task.CompletedTask;
    }
}
