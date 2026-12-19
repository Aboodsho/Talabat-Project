using Infrastructure.Email;
using Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Infrastructure.Background;

internal sealed class BackgroundJobWorker(
    BackgroundJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<BackgroundJobWorker> logger) : BackgroundService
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

    private async ValueTask ProcessJobAsync(BackgroundJob job, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                await ExecuteJobAsync(scope.ServiceProvider, job, cancellationToken);
                logger.LogInformation("Background job completed. Type: {JobType}", job.GetType().Name);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                var jobType = job.GetType().Name;
                if (attempt == MaxAttempts)
                {
                    logger.LogError(
                        "Background job exhausted {MaxAttempts} attempts and was dropped. Type: {JobType}, ErrorType: {ErrorType}",
                        MaxAttempts, jobType, exception.GetType().Name);
                    return;
                }

                var delay = RetryDelays[attempt - 1];
                logger.LogWarning(
                    "Background job failed on attempt {Attempt} of {MaxAttempts}; retrying after {DelaySeconds} seconds. Type: {JobType}, ErrorType: {ErrorType}",
                    attempt, MaxAttempts, delay.TotalSeconds, jobType, exception.GetType().Name);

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

    private static Task ExecuteJobAsync(IServiceProvider services, BackgroundJob job, CancellationToken cancellationToken)
        => job switch
        {
            EmailBackgroundJob email => SendEmailAsync(services, email, cancellationToken),
            MessageBackgroundJob message => services.GetRequiredKeyedService<IMessageSender>(MessageSenderKey.Value)
                .SendAsync(message.ToPhone, message.Channel, message.Body, cancellationToken),
            _ => throw new InvalidOperationException($"Unknown background job type '{job.GetType().Name}'.")
        };

    private static Task SendEmailAsync(IServiceProvider services, EmailBackgroundJob job, CancellationToken cancellationToken)
    {
        var sender = services.GetRequiredKeyedService<IEmailService>(EmailSenderKey.Value);
        return job.Kind switch
        {
            EmailJobKind.Confirmation => sender.SendEmailConfirmationAsync(
                job.ToEmail, job.FullName, job.UserId!.Value, job.Token!, cancellationToken),
            EmailJobKind.PasswordReset => sender.SendPasswordResetAsync(
                job.ToEmail, job.FullName, job.UserId!.Value, job.Token!, cancellationToken),
            EmailJobKind.PasswordChanged => sender.SendPasswordChangedAsync(
                job.ToEmail, job.FullName, cancellationToken),
            EmailJobKind.OrderPlaced => sender.SendOrderPlacedAsync(
                job.ToEmail, job.FullName, job.OrderId!.Value, job.Status!, job.TrackingNumber, job.Carrier, cancellationToken),
            EmailJobKind.OrderStatus => sender.SendOrderStatusAsync(
                job.ToEmail, job.FullName, job.OrderId!.Value, job.Status!, job.TrackingNumber, job.Carrier, cancellationToken),
            EmailJobKind.AdminNewOrder => sender.SendAdminNewOrderAsync(
                job.ToEmail, job.FullName, job.OrderId!.Value, job.CustomerId!.Value, job.Status!, cancellationToken),
            _ => throw new InvalidOperationException($"Unknown email job type '{job.Kind}'.")
        };
    }
}
