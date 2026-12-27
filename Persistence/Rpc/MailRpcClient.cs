using Application.Core.Notifications;
using Application.Interfaces.Mail;
using Domain.Models.Notifications;
using EdjCase.JsonRpc.Client;
using EdjCase.JsonRpc.Common;
using Newtonsoft.Json.Linq;

namespace Persistence.Rpc;

public class MailRpcClient(RpcClient client, UnsubscribeKeys keys) : INotificationMailer
{
    private record Answer(bool IsSuccess, bool Retry);

    public async Task<MailOutcome> SendAsync(NotificationLetter letter)
    {
        var request = new RpcRequest(new RpcId(1), "SendNotifications", new RpcParameters(new Dictionary<string, object>
        {
            ["email"] = letter.Email,
            ["language"] = letter.Language ?? string.Empty,
            ["unsubscribeKey"] = keys.For(letter.MailKey),
            // JRaw: the client writes with Newtonsoft, which knows nothing of a JsonElement.
            ["items"] = letter.Items
                .Select(n => new { code = n.Code, args = new JRaw(n.EventArgs), count = n.Count, link = n.Link })
                .ToList(),
        }));
        try
        {
            var response = await client.SendAsync<Answer>(request);
            if (response.HasError || response.Result is not { } answer) return MailOutcome.Lost;
            return answer.IsSuccess ? MailOutcome.Sent : answer.Retry ? MailOutcome.NotSent : MailOutcome.Lost;
        }
        catch (Exception ex)
        {
            // Never connected: nothing was asked of the mail service. After anything else the letter may be on its way.
            for (Exception? at = ex; at != null; at = at.InnerException)
                if (at is HttpRequestException { HttpRequestError: HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError })
                    return MailOutcome.NotSent;
            return MailOutcome.Lost;
        }
    }
}
