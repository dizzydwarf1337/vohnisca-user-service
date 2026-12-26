using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using api.Core.Configuration.Middleware;
using Application.Commands.User.FriendRequests.RejectFriendRequest;
using Application.Commands.User.FriendRequests.SendFriendRequest;
using Application.Commands.User.Users.UpdateUserData;
using Application.Core.Mediatr.Behaviors;
using Application.Core.Responses;
using Application.Queries.User.FriendRequests.GetFriends;
using Application.Queries.User.GetUser;
using Domain.Common;
using Domain.Interfaces.Users;
using Domain.Models.Users;
using EdjCase.JsonRpc.Router;
using FluentValidation;
using LanguageExt;
using LanguageExt.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Tests;

// What a refusal is beside its English text: the code, the args and the fields of the form (DomainError, RpcResponse).
public class RefusalTests
{
    private static DomainError Refused<T>(Either<Error, T> result) => Assert.IsType<DomainError>(result.Match(_ => null!, e => e));

    // Through the behaviors a request goes through, as InfrastructureConfig orders them.
    private static async Task<DomainError> Refused<TRequest>(TRequest request, IValidator<TRequest> validator) where TRequest : notnull
    {
        var rules = new ValidationBehavior<TRequest, Either<Error, Unit>>([validator]);
        return Refused(await new ExceptionBehavior<TRequest, Either<Error, Unit>>()
            .Handle(request, _ => rules.Handle(request, _ => throw new InvalidOperationException(), default), default));
    }

    [Fact]
    public async Task AFormsRules_AreTheAnswer_NotAFailureOfOurs()
    {
        var error = await Refused(new SendFriendRequestCommand { UserName = "" }, new SendFriendRequestCommandValidator());
        Assert.Equal(("'Username' must not be empty.", 422, "validation.failed"), (error.Message, error.Code, error.ErrorCode));
        Assert.Equal(("userName", "validation.required"), (error.FieldErrors![0].Field, error.FieldErrors[0].Code));
    }

    [Fact]
    public async Task AFormsRules_SayEveryFieldThatIsWrong()
    {
        var profile = await Refused(new UpdateUserDataCommand { UserData = new() { UserName = new string('x', 51), Bio = new string('x', 1001) } }, new UpdateUserDataCommandValidator());
        Assert.Equal([("userData.userName", "validation.too-long", "50"), ("userData.bio", "validation.too-long", "1000")],
            profile.FieldErrors!.Select(f => (f.Field, f.Code!, f.Args!["max"].Text)));

        var page = await Refused(new GetFriendsQuery { Pagination = new() { Page = -1, PageSize = 0 } }, new GetFriendsQueryValidator());
        Assert.Equal([("pagination.page", "validation.out-of-range"), ("pagination.pageSize", "validation.required"), ("pagination.pageSize", "validation.out-of-range")],
            page.FieldErrors!.Select(f => (f.Field, f.Code!)));
        Assert.Equal("1", page.FieldErrors![0].Args!["min"].Text);
    }

    [Fact]
    public async Task AnException_IsUnexpected_AndDoesNotSayWhy()
    {
        var error = Refused(await new ExceptionBehavior<string, Either<Error, Unit>>().Handle("", _ => throw new InvalidOperationException("the table"), default));
        Assert.Equal(("An unexpected error occurred.", 500, "common.unexpected"), (error.Message, error.Code, error.ErrorCode));
    }

    // One meaning is one code, wherever it is refused, and the text and the status are what they were.
    [Fact]
    public void TheSameMeaning_IsTheSameCode()
    {
        FriendRequest Pending() => FriendRequest.Create(Guid.NewGuid(), Guid.NewGuid()).Match(r => r, _ => null!);
        var rejected = Pending();
        rejected.Reject();
        DomainError[] decided = [Refused(rejected.Accept()), Refused(rejected.Reject()), Refused(rejected.Cancel())];
        Assert.All(decided, e => Assert.Equal(("friend-request.already-decided", 0), (e.ErrorCode, e.Code)));
        Assert.Equal(["You cannot accept non pending request.", "Friend request already rejected.", "You cannot cancel non pending request."], decided.Select(e => e.Message));
        Assert.Equal("friend-request.still-pending", Refused(Pending().Delete()).ErrorCode);
        var me = Guid.NewGuid();
        Assert.Equal("friend-request.to-yourself", Refused(FriendRequest.Create(me, me)).ErrorCode);
    }

    // A repository where nothing is found, whatever is asked by its id.
    public class Empty<T> : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name == "GetByIdAsync"
            ? Task.FromResult(Option<T>.None)
            : throw new NotSupportedException(method.Name);
    }

    [Fact]
    public async Task WhatIsNotThere_IsNotFound_NotAFailureOfOurs()
    {
        var users = DispatchProxy.Create<IUserRepository, Empty<User>>();
        var user = Refused(await new GetUserQueryHandler(users).Handle(new() { Id = Guid.NewGuid() }, default));
        Assert.Equal(("user.not-found", 404), (user.ErrorCode, user.Code));

        var requests = DispatchProxy.Create<IFriendRequestRepository, Empty<FriendRequest>>();
        var command = new RejectFriendRequestCommand { Id = Guid.NewGuid(), AuthorizeData = new(Guid.NewGuid(), "", "") };
        var request = Refused(await new RejectFriendRequestCommandHandler(requests).Handle(command, default));
        Assert.Equal(("friend-request.not-found", 404), (request.ErrorCode, request.Code));
    }

    [Fact]
    public void TheEnvelope_AddsTheCodeBesideTheTextAndTheStatus()
    {
        var known = RpcResponse<string>.Failure(Refusal.NameTaken);
        Assert.Equal(("Username already taken", 0, "user.name-taken", "userData.userName"), (known.Error, known.StatusCode, known.ErrorCode, known.FieldErrors![0].Field));

        foreach (var error in new[] { Error.New("boom"), DomainError.New("boom"), Error.New("boom", new Exception("x")) })
        {
            var unknown = RpcResponse<string>.Failure(error);
            Assert.Equal((error.Message, error.Code, "common.unexpected"), (unknown.Error, unknown.StatusCode, unknown.ErrorCode));
        }
    }

    // The answer lies two objects deep in the JSON-RPC one, and a reason holds a reason.
    [Fact]
    public void ANestedReason_FitsTheServersDepth()
    {
        var services = new ServiceCollection();
        services.AddLogging().AddAppServices(new ConfigurationBuilder().AddInMemoryCollection([new("Jwt:Secret", new string('x', 32))]).Build());
        var options = services.BuildServiceProvider().GetRequiredService<IOptions<RpcServerConfiguration>>().Value.JsonSerializerSettings!;

        var reason = Message.Of("a.b", $"{new NameRef("Лира"):name}");
        for (var i = 0; i < 4; i++) reason = Message.Of("common.with-reason", $"{reason:reason}");
        var answer = new { result = RpcResponse<string>.Failure(DomainError.Of(reason).At("name")) };

        Assert.Contains("Лира", Regex.Unescape(JsonSerializer.Serialize(answer, options)));
    }

    // ---- errors-user.json: the codes the client has phrases for ----

    private sealed record Listed(string En, string[] Args);

    private static readonly Dictionary<string, Listed> Codes = JsonSerializer.Deserialize<Dictionary<string, Listed>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "errors-user.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    private static IEnumerable<(string File, string Line)> Sources([CallerFilePath] string here = "")
    {
        var root = Path.GetDirectoryName(Path.GetDirectoryName(here))!;
        return new[] { "Domain", "Application", "Persistence", "api" }
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(root, p), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains("/obj/") && !f.Contains("/bin/") && !f.Contains("/Migrations/"))
            .SelectMany(f => File.ReadLines(f).Select(line => (Path.GetFileName(f), line)));
    }

    [Fact]
    public void EveryCodeSaid_IsListed_WithItsArgs()
    {
        var said = Sources().SelectMany(s => Regex.Matches(s.Line, """\b(?:Of|Message)\("([^"\s]+\.[^"\s]+)"(, \$".*?"(?=\)|, [\dRC]))?""")
            .Select(m => (s.File, Code: m.Groups[1].Value, Args: Regex.Matches(m.Groups[2].Value, @":(\w+)\}").Select(a => a.Groups[1].Value).ToArray()))).ToList();

        Assert.Equal(Codes.Keys.Order(), said.Select(s => s.Code).Distinct().Order());
        // The values of a form (Invalid) put their args in by hand.
        Assert.All(said.Where(s => s.File != "Invalid.cs"), s => Assert.Equal((s.Code, string.Join(",", Codes[s.Code].Args.Order())), (s.Code, string.Join(",", s.Args.Order()))));
        Assert.All(Codes, c =>
        {
            Assert.Matches("^[a-z][a-z0-9-]*\\.[a-z][a-z0-9-]*$", c.Key);
            Assert.True(c.Key.Length <= 60);
            Assert.NotEmpty(c.Value.En);
        });
    }

    // Without a code a person reads "something went wrong": only what no method of the service reaches is left so.
    [Fact]
    public void WhatHasNoCode_IsNotReached()
    {
        // The chats have no methods, nor have the notifications; a profile is made by the bus, which nobody reads an answer of.
        string[] unreached =
        [
            "Chat.cs", "Message.cs", "MessageAttachment.cs", "MessageReadStatus.cs", "MessageReadStatusRepository.cs", "Notification.cs",
            "SendNotificationCommandHandler.cs", "MarkAsReadNotificationCommandHandler.cs", "MarkAsUnreadNotificationCommandHandler.cs",
            "UserCreatedConsumer.cs", "CreateUserDataCommandHandler.cs",
        ];
        var left = Sources().Where(s => Regex.IsMatch(s.Line, @"(?<!\w)Error\.New\(") && !unreached.Contains(s.File)).GroupBy(s => s.File).ToDictionary(g => g.Key, g => g.Count());
        // Making, blocking and deleting a user; the storage's own failure, which is unexpected to the caller.
        Assert.Equal(new Dictionary<string, int> { ["CloudflareR2BlobStorage.cs"] = 2, ["User.cs"] = 8 }, left);
    }
}
