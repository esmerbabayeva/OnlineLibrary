namespace Liber.Application.Emails;

public sealed record EmailMessage(string To, string Subject, string HtmlBody);

public interface IEmailQueue
{
    ValueTask EnqueueAsync(EmailMessage message, CancellationToken ct);
}
