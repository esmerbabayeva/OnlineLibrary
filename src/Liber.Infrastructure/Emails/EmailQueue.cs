using System.Threading.Channels;
using Liber.Application.Emails;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Liber.Infrastructure.Emails;

public sealed record QueuedEmail(EmailMessage Message, int FailedAttempts);

public sealed class EmailQueue(ILogger<EmailQueue> logger) : IEmailQueue
{
    // When the mail server is down for long, a reader must not wait for a place in the queue.
    private readonly Channel<QueuedEmail> _channel = Channel.CreateBounded<QueuedEmail>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropWrite },
        _ => logger.LogError("The email queue is full, an email was dropped"));

    public ValueTask EnqueueAsync(EmailMessage message, CancellationToken ct) => _channel.Writer.WriteAsync(new QueuedEmail(message, 0), ct);

    public void Return(QueuedEmail email) => _channel.Writer.TryWrite(email);

    public IAsyncEnumerable<QueuedEmail> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

public sealed class EmailWorker(
    EmailQueue queue, IEmailSender sender, IHostEnvironment environment, TimeProvider clock, ILogger<EmailWorker> logger) : BackgroundService
{
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (sender is FileEmailSender && !environment.IsDevelopment())
            logger.LogWarning("Smtp:Host is not set. Emails are written to App_Data/emails and do not reach the readers");

        await foreach (var email in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await sender.SendAsync(email.Message, stoppingToken);
            }
            // A timeout is reported as a cancellation too, and it must not end the worker.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                HandleFailure(email, exception, stoppingToken);
            }
        }
    }

    private void HandleFailure(QueuedEmail email, Exception exception, CancellationToken stoppingToken)
    {
        if (IsFinal(exception) || email.FailedAttempts >= RetryDelays.Length)
        {
            logger.LogError(exception, "Email could not be sent after {Attempts} attempts", email.FailedAttempts + 1);
            return;
        }

        var delay = RetryDelays[email.FailedAttempts];
        logger.LogWarning(exception, "Email could not be sent, next attempt in {Delay}", delay);
        // The other emails do not wait for this one.
        _ = ReturnLaterAsync(email with { FailedAttempts = email.FailedAttempts + 1 }, delay, stoppingToken);
    }

    private async Task ReturnLaterAsync(QueuedEmail email, TimeSpan delay, CancellationToken stoppingToken)
    {
        await Task.Delay(delay, clock, stoppingToken);
        queue.Return(email);
    }

    /// <summary>Codes from 500 on mean that the server will not take this email later either, for example for an unknown address.</summary>
    private static bool IsFinal(Exception exception) => exception is SmtpCommandException { StatusCode: >= (SmtpStatusCode)500 };
}
