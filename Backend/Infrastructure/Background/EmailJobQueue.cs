using System.Threading.Channels;

namespace Infrastructure.Background;

internal enum EmailJobKind
{
    Confirmation,
    PasswordReset,
    PasswordChanged
}

internal sealed record EmailJob(
    EmailJobKind Kind,
    string ToEmail,
    string FullName,
    Guid? UserId = null,
    string? Token = null);

internal sealed class EmailJobQueue
{
    private readonly Channel<EmailJob> _channel = Channel.CreateBounded<EmailJob>(
        new BoundedChannelOptions(500)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });

    internal ValueTask EnqueueAsync(EmailJob job, CancellationToken cancellationToken)
        => _channel.Writer.WriteAsync(job, cancellationToken);

    internal IAsyncEnumerable<EmailJob> ReadAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);

    internal void Complete() => _channel.Writer.TryComplete();
}
