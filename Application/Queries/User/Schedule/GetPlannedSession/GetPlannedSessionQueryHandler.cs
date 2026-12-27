using Application.Core.Schedule;
using Application.Interfaces.Data;
using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using MediatR;

namespace Application.Queries.User.Schedule.GetPlannedSession;

public class GetPlannedSessionQueryHandler(IUserData data) : IRequestHandler<GetPlannedSessionQuery, Either<Error, SessionView>>
{
    public async Task<Either<Error, SessionView>> Handle(GetPlannedSessionQuery query, CancellationToken cancellationToken)
        => await data.SessionOf(query.Id, query.AuthorizeData.UserId, cancellationToken) is { } session
            ? (await data.ViewsOf([session], query.AuthorizeData.UserId, cancellationToken))[0]
            : Refusal.SessionNotFound;
}
