using Basemix.Shared;

namespace Basemix.Services;

/// <summary>
/// Executes shared route strings through Shell navigation.
/// </summary>
public class ShellNavigator : INavigator
{
    private readonly ErrorContext errorContext;

    public ShellNavigator(ErrorContext errorContext)
    {
        this.errorContext = errorContext;
    }

    public void NavigateTo(string uri)
    {
        MainThread.BeginInvokeOnMainThread(() => _ = this.NavigateToAsync(uri));
    }

    public void Back()
    {
        MainThread.BeginInvokeOnMainThread(() => _ = this.BackAsync());
    }

    private async Task NavigateToAsync(string uri)
    {
        try
        {
            var route = RouteMap.Map(uri);
            await Shell.Current.GoToAsync(route);
        }
        catch (Exception e)
        {
            this.errorContext.LastError = $"Navigation to '{uri}' failed: {e}";
        }
    }

    private async Task BackAsync()
    {
        try
        {
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception e)
        {
            this.errorContext.LastError = $"Navigation back failed: {e}";
        }
    }
}
