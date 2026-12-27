using Application.Core.Notifications;
using Application.Interfaces.Mail;
using EdjCase.JsonRpc.Client;
using Persistence.Rpc;

namespace api.Core.Configuration.Infrastructure;

public static class HttpRpcClients
{
    public static IServiceCollection AddHttpRpcClients(this IServiceCollection services, IConfiguration configuration)
    {
        var mailServiceUri = new Uri(configuration["RpcServices:MailService"]!);
        services.AddSingleton<INotificationMailer>(provider => new MailRpcClient(
            new HttpRpcClientBuilder(mailServiceUri).Build(), provider.GetRequiredService<UnsubscribeKeys>()));
        return services;
    }
}
