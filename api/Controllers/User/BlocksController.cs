using Application.Commands.User.Blocks.BlockUser;
using Application.Commands.User.Blocks.UnblockUser;
using Application.Queries.User.GetBlockedUsers;
using MediatR;

namespace api.Controllers.User;

public class BlocksController(IMediator mediator) : BaseController(mediator)
{
    public async Task<object> BlockUser(BlockUserCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> UnblockUser(UnblockUserCommand request)
        => await HandleRpcResponse(request);

    public async Task<object> GetBlockedUsers()
        => await HandleRpcResponse(new GetBlockedUsersQuery());
}
