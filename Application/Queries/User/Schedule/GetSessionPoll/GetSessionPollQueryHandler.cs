using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;

namespace Application.Queries.User.Schedule.GetSessionPoll;

public class GetSessionPollQueryHandler(IUserData data, TimeProvider time) : IRequestHandler<GetSessionPollQuery, Either<Error, PollView>>
{
    public async Task<Either<Error, PollView>> Handle(GetSessionPollQuery query, CancellationToken cancellationToken)
        => await data.PollOf(query.Id, query.AuthorizeData.UserId, cancellationToken) is { } poll
            ? (await data.ViewsOf([poll], query.AuthorizeData.UserId, time.GetUtcNow().UtcDateTime, cancellationToken))[0]
            : Refusal.PollNotFound;
}
