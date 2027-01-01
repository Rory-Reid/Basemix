namespace Basemix.Shared;

/// <summary>Serializes operations for one native page. Call from the UI thread.</summary>
public sealed class NativePageOperations(Func<Exception, Task> reportError)
{
    private bool running;
    private Func<Task>? pendingRefresh;

    public Task RunExclusiveAsync(Func<Task> action) =>
        this.running ? Task.CompletedTask : this.RunAsync(action);

    /// <summary>Records a refresh request and returns immediately if an operation is already running.</summary>
    public Task RequestRefreshAsync(Func<Task> refresh)
    {
        if (!this.running)
        {
            return this.RunAsync(refresh);
        }

        // Read current inputs when the pending refresh runs.
        this.pendingRefresh = refresh;
        return Task.CompletedTask;
    }

    private async Task RunAsync(Func<Task> action)
    {
        this.running = true;
        try
        {
            Func<Task>? next = action;
            while (next != null)
            {
                try
                {
                    await next();
                }
                catch (Exception error)
                {
                    await reportError(error);
                }

                next = this.pendingRefresh;
                this.pendingRefresh = null;
            }
        }
        finally
        {
            this.running = false;
        }
    }
}
