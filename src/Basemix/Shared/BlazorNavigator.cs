using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Shared;

/// <summary>
/// Routes ViewModel navigation requests through Blazor's NavigationManager and browser history.
/// </summary>
public class BlazorNavigator(NavigationManager navigationManager, IJSRuntime jsRuntime) : INavigator
{
    public Task NavigateToAsync(string uri)
    {
        navigationManager.NavigateTo(uri);
        return Task.CompletedTask;
    }

    public async Task BackAsync() => await jsRuntime.GoBackAsync();
}
