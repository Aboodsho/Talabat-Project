using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Background
{
    /// Runs in the background for the whole life of the app and executes queued jobs.
    public sealed class BackgroundJobWorker(
        BackgroundJobQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<BackgroundJobWorker> logger) : BackgroundService
    {
        private const int MaxAttempts = 3;
        private const int MaxParallelJobs = 4;
        private static readonly TimeSpan[] Backoff = { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10) };

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                // Up to 4 jobs at the same time: one slow SMTP call does not block the others
                await Parallel.ForEachAsync(
                    queue.Reader.ReadAllAsync(stoppingToken),
                    new ParallelOptions { MaxDegreeOfParallelism = MaxParallelJobs, CancellationToken = stoppingToken },
                    RunJobAsync);
            }
            catch (OperationCanceledException)
            {
                // normal shutdown
            }
        }

        private async ValueTask RunJobAsync(BackgroundJob job, CancellationToken ct)
        {
            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    // New scope per job: scoped services (DbContext, UserManager...) live only for this job
                    using var scope = scopeFactory.CreateScope();
                    await job.Work(scope.ServiceProvider, ct);
                    return;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (attempt == MaxAttempts)
                    {
                        logger.LogError(ex, "Background job '{Job}' failed after {Attempts} attempts and was dropped", job.Name, attempt);
                        return;
                    }

                    logger.LogWarning(ex, "Background job '{Job}' failed (attempt {Attempt}/{Max}), retrying", job.Name, attempt, MaxAttempts);
                    try { await Task.Delay(Backoff[attempt - 1], ct); }
                    catch (OperationCanceledException) { return; }
                }
            }
        }
    }
}
