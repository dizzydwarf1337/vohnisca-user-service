using Application.Commands.User.Settings.UpdateSettings;
using Application.Queries.User.Settings.GetSettings;
using MediatR;

namespace api.Controllers.User;

public class SettingsController(IMediator mediator) : BaseController(mediator)
{
    public async Task<object> GetSettings()
        => await HandleRpcResponse(new GetSettingsQuery());

    public async Task<object> UpdateSettings(UpdateSettingsCommand request)
        => await HandleRpcResponse(request);
}
