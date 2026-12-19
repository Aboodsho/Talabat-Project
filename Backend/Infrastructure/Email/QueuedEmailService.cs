using Infrastructure.Background;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Infrastructure.Email;

internal sealed class QueuedEmailService(
    EmailJobQueue queue,
    ILogger<QueuedEmailService> logger) : IEmailService
{
    public Task SendEmailConfirmationAsync(
        string toEmail, string fullName, Guid userId, string token,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailJob(EmailJobKind.Confirmation, toEmail, fullName, userId, token), cancellationToken);

    public Task SendPasswordResetAsync(
        string toEmail, string fullName, Guid userId, string token,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailJob(EmailJobKind.PasswordReset, toEmail, fullName, userId, token), cancellationToken);

    public Task SendPasswordChangedAsync(
        string toEmail, string fullName,
        CancellationToken cancellationToken = default)
        => EnqueueAsync(new EmailJob(EmailJobKind.PasswordChanged, toEmail, fullName), cancellationToken);

    private async Task EnqueueAsync(EmailJob job, CancellationToken cancellationToken)
    {
        await queue.EnqueueAsync(job, cancellationToken);
        logger.LogInformation("Email job queued. Type: {JobType}", job.Kind);
    }
}
