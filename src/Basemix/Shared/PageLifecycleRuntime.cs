namespace Basemix.Shared;

/// <summary>
/// Tracks whether automatic appearance refreshes are suspended while a caller-owned interaction
/// (for example a modal picker) is in progress. Pure and thread-safe so it can be tested on net10.0.
/// </summary>
public sealed class AppearanceRefreshGuard
{
    private int suspensions;

    public bool IsSuspended => Volatile.Read(ref this.suspensions) > 0;

    public IDisposable Suspend()
    {
        Interlocked.Increment(ref this.suspensions);
        return new Suspension(this);
    }

    private void Resume() => Interlocked.Decrement(ref this.suspensions);

    private sealed class Suspension(AppearanceRefreshGuard owner) : IDisposable
    {
        private int disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref this.disposed, 1) == 0)
            {
                owner.Resume();
            }
        }
    }
}

/// <summary>
/// Holds the loaded-superseded bookkeeping for a page lifecycle host. A load only marks the page
/// as loaded when it is still the newest generation and completed without throwing.
/// </summary>
public sealed class LoadGenerationTracker
{
    private int generation;
    private bool hasLoaded;

    public LoadGenerationTracker(bool initiallyLoaded = false)
    {
        this.hasLoaded = initiallyLoaded;
    }

    public bool HasLoaded => this.hasLoaded;

    public PageLoadAction GetAction(PageLoadMode mode) =>
        PageLifecyclePolicy.GetAction(mode, this.hasLoaded);

    public int BeginLoad() => Interlocked.Increment(ref this.generation);

    public bool IsCurrent(int token) => token == Volatile.Read(ref this.generation);

    public void MarkLoaded(int token)
    {
        if (this.IsCurrent(token))
        {
            this.hasLoaded = true;
        }
    }

    public void Supersede() => Interlocked.Increment(ref this.generation);
}
