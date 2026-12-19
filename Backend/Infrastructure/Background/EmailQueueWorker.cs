using Infrastructure.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Infrastructure.Background;

internal sealed class EmailQueueWorker(
    EmailJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<EmailQueueWorker> logger) : BackgroundService
{
    private const int MaxAttempts = 3;
    private const int MaxParallelJobs = 4;
    private static readonly TimeSpan[] RetryDelays =
    {
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(10)
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Parallel.ForEachAsync(
                queue.ReadAllAsync(stoppingToken),
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = MaxParallelJobs,
                    CancellationToken = stoppingToken
                },
                ProcessJobAsync);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Complete();

        if (ExecuteTask is { } executeTask)
        {
            try
            {
                await executeTask.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Let the host's shutdown timeout cancel outstanding work below.
            }
        }

        await base.StopAsync(cancellationToken);
    }

    private async ValueTask ProcessJobAsync(EmailJob job, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                var sender = scope.ServiceProvider.GetRequiredKeyedService<IEmailService>(EmailSenderKey.Value);
                await SendAsync(sender, job, cancellationToken);
                logger.LogInformation("Email job completed. Type: {JobType}", job.Kind);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                if (attempt == MaxAttempts)
                {
                    logger.LogError(
                        "Email job exhausted {MaxAttempts} attempts and was dropped. Type: {JobType}, ErrorType: {ErrorType}",
                        MaxAttempts, job.Kind, exception.GetType().Name);
                    return;
                }

                var delay = RetryDelays[attempt - 1];
                logger.LogWarning(
                    "Email job failed on attempt {Attempt} of {MaxAttempts}; retrying after {DelaySeconds} seconds. Type: {JobType}, ErrorType: {ErrorType}",
                    attempt, MaxAttempts, delay.TotalSeconds, job.Kind, exception.GetType().Name);

                try
                {
                    await Task.Delay(delay, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }

    private static Task SendAsync(IEmailService sender, EmailJob job, CancellationToken cancellationToken)
        => job.Kind switch
        {
            EmailJobKind.Confirmation => sender.SendEmailConfirmationAsync(
                job.ToEmail, job.FullName, job.UserId!.Value, job.Token!, cancellationToken),
            EmailJobKind.PasswordReset => sender.SendPasswordResetAsync(
                job.ToEmail, job.FullName, job.UserId!.Value, job.Token!, cancellationToken),
            EmailJobKind.PasswordChanged => sender.SendPasswordChangedAsync(
                job.ToEmail, job.FullName, cancellationToken),
            _ => throw new InvalidOperationException($"Unknown email job type '{job.Kind}'.")
        };
}
