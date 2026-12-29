using Basemix.Shared;

namespace Basemix.Tests.sdk;

internal class TestNavigationManager : INavigator
{
    public string CurrentUri { get; private set; } = "";
    public int BackCount { get; private set; }

    public Task NavigateToAsync(string uri)
    {
        this.CurrentUri = uri;
        return Task.CompletedTask;
    }

    public Task BackAsync()
    {
        this.BackCount++;
        return Task.CompletedTask;
    }
}
