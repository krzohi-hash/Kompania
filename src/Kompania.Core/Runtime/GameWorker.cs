using System.Runtime.ExceptionServices;

namespace Kompania.Core.Runtime;

public sealed class GameWorker : IDisposable
{
    private readonly object gate = new();
    private readonly Thread thread;
    private ExceptionDispatchInfo? failure;
    private bool paused;
    private bool parked;
    private bool stopping;
    private bool completed;
    private bool started;
    private long frame;

    public GameWorker(Action run)
    {
        thread = new Thread(() =>
        {
            try { run(); }
            catch (OperationCanceledException) when (stopping) { }
            catch (Exception error)
            {
                lock (gate) failure = ExceptionDispatchInfo.Capture(error);
            }
            finally
            {
                lock (gate)
                {
                    completed = true;
                    Monitor.PulseAll(gate);
                }
            }
        }) { IsBackground = true, Name = "Legion logic" };
    }

    public void Start()
    {
        started = true;
        thread.Start();
    }

    public void Checkpoint()
    {
        lock (gate)
        {
            while (paused && !stopping)
            {
                parked = true;
                Monitor.PulseAll(gate);
                Monitor.Wait(gate);
            }
            parked = false;
            if (stopping) throw new OperationCanceledException();
        }
    }

    public void WaitForFrame()
    {
        lock (gate)
        {
            var observed = frame;
            parked = true;
            Monitor.PulseAll(gate);
            while ((frame == observed || paused) && !stopping)
                Monitor.Wait(gate);
            parked = false;
            if (stopping) throw new OperationCanceledException();
        }
    }

    public void BeginRender()
    {
        lock (gate)
        {
            paused = true;
            while (!parked && !completed) Monitor.Wait(gate);
            failure?.Throw();
        }
    }

    public void EndRender()
    {
        lock (gate)
        {
            paused = false;
            frame++;
            Monitor.PulseAll(gate);
        }
    }

    public void Pause()
    {
        lock (gate) paused = true;
    }

    public void Resume()
    {
        EndRender();
    }

    public void ThrowIfFailed()
    {
        lock (gate) failure?.Throw();
    }

    public void Dispose()
    {
        lock (gate)
        {
            stopping = true;
            paused = false;
            Monitor.PulseAll(gate);
        }
        if (started && !thread.Join(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Legion logic did not stop within five seconds.");
    }
}
