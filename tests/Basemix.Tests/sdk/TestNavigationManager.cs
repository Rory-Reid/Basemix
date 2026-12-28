using Basemix.Shared;

namespace Basemix.Tests.sdk;

internal class TestNavigationManager : INavigator
{
    public string CurrentUri { get; private set; } = "";
    public int BackCount { get; private set; }

    public void NavigateTo(string uri) => this.CurrentUri = uri;

    public void Back() => this.BackCount++;
}
