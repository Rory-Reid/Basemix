using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Shared;

/// <summary>
/// Routes ViewModel navigation requests through Blazor's NavigationManager and browser history.
/// </summary>
public class BlazorNavigator(NavigationManager navigationManager, IJSRuntime jsRuntime) : INavigator
{
    public void NavigateTo(string uri) => navigationManager.NavigateTo(uri);

    public void Back() => _ = jsRuntime.GoBackAsync();
}
