using Application.Commands.User.Users.DeleteProfilePicture;
using Application.Commands.User.Users.RateUser;
using Application.Commands.User.Users.UpdateUserData;
using Application.Queries.User.GetPeople;
using Application.Queries.User.GetUser;
using Application.Queries.User.GetUserStats;
using Application.Queries.User.Me;
using Application.Queries.User.SearchUsers;
using MediatR;

namespace api.Controllers.User;

public class UserController : BaseController
{
    public UserController(IMediator mediator) : base(mediator)
    {
    }

    public async Task<object> UpdateUserData(UpdateUserDataCommand request)
    {
        return await HandleRpcResponse(request);
    }

    public async Task<object> GetMe()
    {
        return await HandleRpcResponse(new GetMeQuery());
    }

    public async Task<object> GetUser(GetUserQuery request)
    {
        return await HandleRpcResponse(request);
    }

    public async Task<object> SearchUsers(SearchUsersQuery request)
        => await HandleRpcResponse(request);

    public async Task<object> GetPeople(GetPeopleQuery request)
        => await HandleRpcResponse(request);

    public async Task<object> RateUser(RateUserCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> GetUserStats(GetUserStatsQuery request)
        => await HandleRpcResponse(request);

    public async Task<object> DeleteProfilePicture()
        => await HandleRpcResponse(new DeleteProfilePictureCommand());
}