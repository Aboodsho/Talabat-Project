using System.Threading.Channels;

namespace Infrastructure.Background
{
    public sealed record BackgroundJob(string Name, Func<IServiceProvider, CancellationToken, Task> Work);

    public interface IBackgroundJobQueue
    {
        /// Returns false if the queue is full (the job is dropped, never blocks the request).
        bool TryEnqueue(string name, Func<IServiceProvider, CancellationToken, Task> work);
    }

    /// In-memory queue: fast and simple, but jobs that are still waiting are LOST if the app restarts.
    /// Production: persist jobs (Outbox table / Hangfire) instead.
    public sealed class BackgroundJobQueue : IBackgroundJobQueue
    {
        private readonly Channel<BackgroundJob> _channel = Channel.CreateBounded<BackgroundJob>(
            new BoundedChannelOptions(capacity: 500)
            {
                FullMode = BoundedChannelFullMode.Wait,   // with TryWrite: returns false instead of waiting
                SingleReader = true,
                SingleWriter = false
            });

        public ChannelReader<BackgroundJob> Reader => _channel.Reader;

        public bool TryEnqueue(string name, Func<IServiceProvider, CancellationToken, Task> work)
            => _channel.Writer.TryWrite(new BackgroundJob(name, work));
    }
}
