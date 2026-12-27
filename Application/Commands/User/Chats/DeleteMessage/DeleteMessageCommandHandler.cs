using Application.Interfaces.Data;
using Application.Interfaces.Realtime;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = LanguageExt.Unit;

namespace Application.Commands.User.Chats.DeleteMessage;

// One's own, for both.
public class DeleteMessageCommandHandler(IUserData data, IUserNotifier notifier) : IRequestHandler<DeleteMessageCommand, Either<Error, Unit>>
{
    public async Task<Either<Error, Unit>> Handle(DeleteMessageCommand command, CancellationToken cancellationToken)
    {
        var message = await data.Messages.Include(m => m.Chat).ThenInclude(c => c.Participants)
            .FirstOrDefaultAsync(m => m.Id == command.Id && m.SenderId == command.AuthorizeData.UserId, cancellationToken);
        if (message is null)
            return Refusal.MessageNotFound;
        if (message.Delete().IsLeft)
            return Unit.Default;

        await data.SaveChangesAsync(cancellationToken);
        foreach (var user in message.Chat.Participants)
            await notifier.MessageDeleted(user.Id, message.ChatId, message.Id);
        return Unit.Default;
    }
}
