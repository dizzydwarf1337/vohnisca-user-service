using System.Data.Common;
using Application.Core.Users;
using Application.Interfaces.Data;
using Domain.Common;
using Domain.Models.Users;
using Domain.Models.Users.Enums;
using LanguageExt;
using LanguageExt.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Commands.User.Users.RateUser;

public class RateUserCommandHandler(IUserData data) : IRequestHandler<RateUserCommand, Either<Error, RateUserCommand.Result>>
{
    private const string UniqueViolation = "23505";

    public async Task<Either<Error, RateUserCommand.Result>> Handle(RateUserCommand command, CancellationToken cancellationToken)
    {
        var voter = command.AuthorizeData.UserId;
        var role = command.Role!.Value;
        if (command.Value is < -1 or > 1)
            return Refusal.WrongVote;
        if (voter == command.UserId)
            return Refusal.OwnNotRated;
        // Whoever sees the profile (GetUser) may rate it: the one blocked doesn't, the one who blocked does.
        if (!await data.Users.AnyAsync(u => u.Id == command.UserId && u.UserSettings.Status == UserStatus.Activated
                && !data.UserBlocks.Any(b => b.BlockerId == u.Id && b.BlockedId == voter), cancellationToken))
            return Refusal.UserNotFound;
        if (!(await data.MayRate(voter, command.UserId, cancellationToken)).Contains(role))
            return Refusal.NotPlayedTogether;

        await Put(voter, command.UserId, role, command.Value, cancellationToken);
        return new RateUserCommand.Result((await data.RatingsOf(command.UserId, voter, cancellationToken)).In(role)!);
    }

    private async Task Put(Guid voter, Guid target, PlayRole role, int value, CancellationToken ct)
    {
        var mine = data.UserVotes.Where(v => v.VoterId == voter && v.TargetId == target && v.Role == role);
        if (value == 0)
        {
            await mine.ExecuteDeleteAsync(ct);
            return;
        }
        Task<int> Change() => mine.ExecuteUpdateAsync(s => s.SetProperty(v => v.Value, value), ct);
        if (await Change() > 0) return;
        data.UserVotes.Add(new UserVote { VoterId = voter, TargetId = target, Role = role, Value = value });
        try { await data.SaveChangesAsync(ct); }
        // Pressed twice at once: the other one has written the vote, this one has the last word.
        catch (DbUpdateException e) when (e.InnerException is DbException { SqlState: UniqueViolation }) { await Change(); }
    }
}
