using Basemix.Shared;

namespace Basemix.Tests.sdk;

public abstract class ViewModelTests<T> : IAsyncLifetime where T : class, IInitializableViewModel, new()
{
    protected T Page { get; private set; } = null!;
    protected abstract T CreatePage();

    public async Task InitializeAsync()
    {
        this.Page = this.CreatePage();
        await this.Page.InitializeAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}
