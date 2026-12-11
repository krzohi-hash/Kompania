using Kompania.Core.Runtime;
using Xunit;

namespace Kompania.Core.Tests;

public sealed class GameWorkerTests
{
    [Fact]
    public void RenderingParksBusyPollingLogicUntilNextFrame()
    {
        var value = 0;
        using var began = new ManualResetEventSlim();
        GameWorker worker = null!;
        worker = new GameWorker(() =>
        {
            began.Set();
            while (true)
            {
                worker.Checkpoint();
                Interlocked.Increment(ref value);
            }
        });
        using (worker)
        {
            worker.Start();
            Assert.True(began.Wait(TimeSpan.FromSeconds(5)));
            for (var i = 0; i < 10; i++)
            {
                worker.BeginRender();
                var before = Volatile.Read(ref value);
                Thread.Sleep(2);
                Assert.Equal(before, Volatile.Read(ref value));
                worker.EndRender();
            }
        }
    }

    [Fact]
    public void PausedFrameWaitCanBeCancelledOnShutdown()
    {
        using var began = new ManualResetEventSlim();
        GameWorker worker = null!;
        worker = new GameWorker(() =>
        {
            began.Set();
            while (true) worker.WaitForFrame();
        });
        worker.Start();
        Assert.True(began.Wait(TimeSpan.FromSeconds(5)));
        worker.Pause();
        worker.Dispose();
    }

    [Fact]
    public void WorkerErrorsAreReportedToTheHost()
    {
        using var worker = new GameWorker(() => throw new InvalidDataException("bad asset"));
        worker.Start();
        Assert.Throws<InvalidDataException>(worker.BeginRender);
    }
}
