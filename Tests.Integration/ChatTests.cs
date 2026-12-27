using Application.Commands.User.Chats.DeleteMessage;
using Application.Commands.User.Chats.OpenChat;
using Application.Commands.User.Chats.ReadChat;
using Application.Commands.User.Chats.SendMessage;
using Application.Commands.User.FriendRequests.AcceptFriendRequest;
using Application.Commands.User.FriendRequests.SendFriendRequest;
using Application.Commands.User.Friends.DeleteFriend;
using Application.Queries.User.Chats.GetChats;
using Application.Queries.User.Chats.GetMessages;
using Application.Queries.User.FriendRequests.GetFriendRequests;
using Application.Queries.User.Me;
using Tests.Integration.Infra;

namespace Tests.Integration;

public class ChatTests : IAsyncLifetime
{
    private readonly World _world = new();
    private Guid _lira, _borin, _other;

    public async Task InitializeAsync()
    {
        await _world.InitializeAsync();
        (_lira, _borin, _other) = (await _world.User("Lira"), await _world.User("Borin"), await _world.User("Other"));
        await _world.Ok(_lira, new SendFriendRequestCommand { UserName = "Borin" });
        await _world.Ok(_borin, new AcceptFriendRequestCommand { Id = (await _world.Ok(_borin, new GetFriendRequestsQuery { Pagination = new() })).Items.Single().Id });
    }

    public Task DisposeAsync() => _world.DisposeAsync();

    private SendMessageCommand Say(Guid chat, string text, Guid? id = null) => new() { Id = id ?? Guid.NewGuid(), ChatId = chat, Content = text };

    [Fact]
    public async Task ThereIsOneChatForAPair_WhoeverOpensIt()
    {
        var chat = await _world.Ok(_lira, new OpenChatCommand { UserId = _borin });
        Assert.Equal((_borin, "Borin", true), (chat.With.Id, chat.With.UserName, chat.CanWrite));
        Assert.Equal(chat.Id, (await _world.Ok(_borin, new OpenChatCommand { UserId = _lira })).Id);
        Assert.Equal("chat.friends-only", await _world.No(_lira, new OpenChatCommand { UserId = _other }));
        Assert.Equal("chat.friends-only", await _world.No(_lira, new OpenChatCommand { UserId = _lira }));
        // Nothing said yet.
        Assert.Empty(await _world.Ok(_borin, new GetChatsQuery()));
    }

    [Fact]
    public async Task OpenedByBothAtOnce_ItIsStillOne()
    {
        var opened = await Task.WhenAll(_world.Ok(_lira, new OpenChatCommand { UserId = _borin }), _world.Ok(_borin, new OpenChatCommand { UserId = _lira }));
        Assert.Equal(opened[0].Id, opened[1].Id);
    }

    [Fact]
    public async Task AMessage_IsSaidOnce_Read_AndTakenBack()
    {
        var chat = (await _world.Ok(_lira, new OpenChatCommand { UserId = _borin })).Id;
        var first = Say(chat, " Hello ");
        Assert.Equal("Hello", (await _world.Ok(_lira, first)).Content);
        // The answer got lost: the same one again.
        await _world.Ok(_lira, first);
        await _world.Ok(_lira, Say(chat, "Are you coming?"));
        Assert.Equal("chat.message-not-found", await _world.No(_borin, Say(chat, "mine", first.Id)));

        var seen = Assert.Single(await _world.Ok(_borin, new GetChatsQuery()));
        Assert.Equal((2, "Are you coming?"), (seen.Unread, seen.LastMessage!.Content));
        Assert.Equal(2, (await _world.Ok(_borin, new GetMeQuery())).UnreadMessages);
        Assert.Equal(0, (await _world.Ok(_lira, new GetMeQuery())).UnreadMessages);

        await _world.Ok(_borin, new ReadChatCommand { ChatId = chat });
        await _world.Ok(_borin, new ReadChatCommand { ChatId = chat });
        Assert.False((await _world.Ok(_borin, new GetMeQuery())).HasUnreadMessages);
        Assert.All((await _world.Ok(_lira, new GetMessagesQuery { ChatId = chat })).Messages, m => Assert.True(m.IsRead));
        Assert.Single(_world.Told, (_lira, "chat read"));

        Assert.Equal("chat.message-not-found", await _world.No(_borin, new DeleteMessageCommand { Id = first.Id }));
        await _world.Ok(_lira, new DeleteMessageCommand { Id = first.Id });
        await _world.Ok(_lira, new DeleteMessageCommand { Id = first.Id });
        var messages = (await _world.Ok(_borin, new GetMessagesQuery { ChatId = chat })).Messages;
        Assert.Equal([(null, true), ("Are you coming?", false)], messages.Select(m => (m.Content, m.IsDeleted)));
        Assert.Contains((_borin, "message deleted"), _world.Told);
    }

    [Fact]
    public async Task TheHistory_ComesInParts_AndIsOfTheTwoAlone()
    {
        var chat = (await _world.Ok(_lira, new OpenChatCommand { UserId = _borin })).Id;
        for (var i = 0; i < 5; i++) await _world.Ok(i % 2 == 0 ? _lira : _borin, Say(chat, $"{i}"));

        var latest = await _world.Ok(_borin, new GetMessagesQuery { ChatId = chat, Take = 2 });
        Assert.Equal(("3 4", true), (string.Join(' ', latest.Messages.Select(m => m.Content)), latest.HasMore));
        var before = await _world.Ok(_borin, new GetMessagesQuery { ChatId = chat, Take = 3, Before = latest.Messages[0].Id });
        Assert.Equal(("0 1 2", false), (string.Join(' ', before.Messages.Select(m => m.Content)), before.HasMore));

        Assert.Equal("chat.not-found", await _world.No(_other, new GetMessagesQuery { ChatId = chat }));
        Assert.Equal("chat.not-found", await _world.No(_other, Say(chat, "hi")));
        Assert.Equal("chat.not-found", await _world.No(_other, new ReadChatCommand { ChatId = chat }));
        Assert.Equal("validation.failed", await _world.No(_lira, Say(chat, new string('x', 4001))));
        Assert.Equal("validation.failed", await _world.No(_lira, Say(chat, "  ")));
    }

    [Fact]
    public async Task AfterTheFriendship_ItIsReadOnly()
    {
        var chat = (await _world.Ok(_lira, new OpenChatCommand { UserId = _borin })).Id;
        await _world.Ok(_lira, Say(chat, "Hello"));
        await _world.Ok(_borin, new DeleteFriendCommand { Id = _lira });

        Assert.Equal("chat.friends-only", await _world.No(_borin, Say(chat, "Hello?")));
        Assert.False(Assert.Single(await _world.Ok(_borin, new GetChatsQuery())).CanWrite);
        Assert.Single((await _world.Ok(_borin, new GetMessagesQuery { ChatId = chat })).Messages);
    }
}
