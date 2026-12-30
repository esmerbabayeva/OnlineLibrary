using Liber.Application.Emails;
using Liber.Infrastructure.Emails;
using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Liber.UnitTests;

public class EmailWorkerTests
{
    private static readonly Exception Timeout = new TaskCanceledException();
    private static readonly Exception UnknownAddress = new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, SmtpStatusCode.MailboxUnavailable, "unknown");
    private static readonly Exception BusyServer = new SmtpCommandException(SmtpErrorCode.MessageNotAccepted, SmtpStatusCode.ServiceNotAvailable, "busy");

    public static TheoryData<Exception, int, int> Failures => new()
    {
        { new ServiceNotConnectedException(), 2, 3 },
        { Timeout, 1, 2 },
        { BusyServer, 10, 4 },
        { UnknownAddress, 10, 1 }
    };

    [Theory]
    [MemberData(nameof(Failures), DisableDiscoveryEnumeration = true)]
    public async Task Failed_email_is_sent_again_a_few_times(Exception failure, int failures, int expectedAttempts)
    {
        var sender = new FailingSender(failure, failures);
        var queue = new EmailQueue(NullLogger<EmailQueue>.Instance);
        using var worker = new EmailWorker(queue, sender, new TestEnvironment(), new HurriedTime(), NullLogger<EmailWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);

        await queue.EnqueueAsync(new EmailMessage("a@example.com", "Birinci", ""), CancellationToken.None);
        await sender.WaitForAttemptsAsync(expectedAttempts);
        await Task.Delay(50);
        await queue.EnqueueAsync(new EmailMessage("b@example.com", FailingSender.Last, ""), CancellationToken.None);
        await sender.LastArrived.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(expectedAttempts, sender.Attempts);
        await worker.StopAsync(CancellationToken.None);
    }

    private sealed class FailingSender(Exception failure, int failures) : IEmailSender
    {
        public const string Last = "Sonuncu";
        private readonly TaskCompletionSource _last = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _attempts;

        public int Attempts => Volatile.Read(ref _attempts);
        public Task LastArrived => _last.Task;

        public Task SendAsync(EmailMessage message, CancellationToken ct)
        {
            if (message.Subject == Last) _last.SetResult();
            else if (Interlocked.Increment(ref _attempts) <= failures) return Task.FromException(failure);
            return Task.CompletedTask;
        }

        public async Task WaitForAttemptsAsync(int count)
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (Attempts < count) await Task.Delay(10, limit.Token);
        }
    }

    /// <summary>Every wait ends at once.</summary>
    private sealed class HurriedTime : TimeProvider
    {
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            base.CreateTimer(callback, state, dueTime > TimeSpan.Zero ? TimeSpan.Zero : dueTime, period);
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Liber";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
