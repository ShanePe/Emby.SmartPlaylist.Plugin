using SmartPlaylist.Infrastructure.Queue;

namespace SmartPlaylist.Tests;

public class AutoDequeueQueueTests
{
    [Fact]
    public async Task Enqueued_items_are_batched_after_the_inactivity_window()
    {
        var flushed = new TaskCompletionSource<int[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var queue = new AutoDequeueQueue<int>(
            items => flushed.TrySetResult(items.ToArray()),
            new AutoDequeueQueueConfig
            {
                InactiveDequeueTime = TimeSpan.FromMilliseconds(500),
                AbsoluteDequeueTime = TimeSpan.FromSeconds(2),
                MaxItemsLimit = 10
            });

        queue.Enqueue(1);
        await Task.Delay(100);
        queue.Enqueue(2);
        await Task.Delay(150);

        Assert.False(flushed.Task.IsCompleted);
        Assert.Equal(new[] { 1, 2 }, await flushed.Task.WaitAsync(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public async Task Absolute_dequeue_time_flushes_during_continuous_activity()
    {
        var flushed = new TaskCompletionSource<int[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var queue = new AutoDequeueQueue<int>(
            items => flushed.TrySetResult(items.ToArray()),
            new AutoDequeueQueueConfig
            {
                InactiveDequeueTime = TimeSpan.FromSeconds(2),
                AbsoluteDequeueTime = TimeSpan.FromSeconds(1),
                MaxItemsLimit = 10
            });

        for (var item = 1; item <= 5; item++)
        {
            queue.Enqueue(item);
            await Task.Delay(150);
        }

        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, await flushed.Task.WaitAsync(TimeSpan.FromSeconds(2)));
    }
}
