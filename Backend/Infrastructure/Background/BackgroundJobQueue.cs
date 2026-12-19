using System.Threading.Channels;
using Core.Enums;

namespace Infrastructure.Background;

internal enum EmailJobKind
{
    Confirmation,
    PasswordReset,
    PasswordChanged,
    OrderPlaced,
    OrderStatus,
    AdminNewOrder
}

internal abstract record BackgroundJob;

internal sealed record EmailBackgroundJob(
    EmailJobKind Kind,
    string ToEmail,
    string FullName,
    Guid? UserId = null,
    string? Token = null,
    Guid? OrderId = null,
    Guid? CustomerId = null,
    string? Status = null,
    string? TrackingNumber = null,
    string? Carrier = null) : BackgroundJob;

internal sealed record MessageBackgroundJob(
    string ToPhone,
    NotificationChannel Channel,
    string Body) : BackgroundJob;

internal sealed class BackgroundJobQueue
{
    private readonly Channel<BackgroundJob> _channel = Channel.CreateBounded<BackgroundJob>(
        new BoundedChannelOptions(500)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });

    internal ValueTask EnqueueAsync(BackgroundJob job, CancellationToken cancellationToken)
        => _channel.Writer.WriteAsync(job, cancellationToken);

    internal IAsyncEnumerable<BackgroundJob> ReadAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);

    internal void Complete() => _channel.Writer.TryComplete();
}
