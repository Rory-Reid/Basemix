using Basemix.Shared;

namespace Basemix.Services;

/// <summary>
/// Executes shared route strings through Shell navigation.
/// </summary>
public class ShellNavigator : INavigator
{
    public Task NavigateToAsync(string uri) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var route = RouteMap.Map(uri);
            await Shell.Current.GoToAsync(route);
        });

    public Task BackAsync() =>
        MainThread.InvokeOnMainThreadAsync(async () => await Shell.Current.GoToAsync(".."));
}
