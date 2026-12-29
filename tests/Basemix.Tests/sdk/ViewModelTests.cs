using Basemix.Shared;

namespace Basemix.Tests.sdk;

public abstract class ViewModelTests<T> : IAsyncLifetime where T : PageViewModel, IInitializableViewModel
{
    protected T Page { get; private set; } = null!;
    protected abstract T CreatePage();

    public async Task InitializeAsync()
    {
        this.Page = this.CreatePage();
        await this.Page.RunLoadAsync(this.Page.InitializeAsync);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}
