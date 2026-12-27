using Application.Core.Notifications;
using Application.Interfaces.Mail;
using Application.Interfaces.Notifications;

namespace api.Core.Workers;

// Sends the letters that have come due and forgets what is old.
public class NotificationWorker(
    IServiceScopeFactory scopes,
    NotificationMail mail,
    INotificationMailer mailer,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan CleanEvery = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cleaned = DateTime.MinValue;
        using var timer = new PeriodicTimer(Every);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var inbox = scope.ServiceProvider.GetRequiredService<INotificationInbox>();
                if (DateTime.UtcNow - cleaned > CleanEvery)
                {
                    await inbox.DeleteOldAsync(stoppingToken);
                    cleaned = DateTime.UtcNow;
                }
                if (mail.Enabled) await SendLetters(inbox, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The type alone: a message of the database may name the person.
                logger.LogError("Notifications: a pass failed ({Error})", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendLetters(INotificationInbox inbox, CancellationToken stoppingToken)
    {
        while (await inbox.ClaimLetterAsync(stoppingToken) is { } letter)
        {
            // From here on without the token: a letter begun is finished, or a restart would lose it.
            var outcome = await mailer.SendAsync(letter);
            if (outcome == MailOutcome.NotSent) await inbox.ReleaseLetterAsync(letter, CancellationToken.None);
            else await inbox.LetterSentAsync(letter, CancellationToken.None);
            logger.Log(outcome == MailOutcome.Sent ? LogLevel.Information : LogLevel.Warning,
                "Notifications: a letter of {Count} events, {Outcome}", letter.Items.Count, outcome);
        }
    }
}
