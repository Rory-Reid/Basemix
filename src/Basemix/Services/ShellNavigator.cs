using System.Text.RegularExpressions;
using Basemix.Shared;

namespace Basemix.Services;

/// <summary>
/// Maps the shared route strings used by ViewModels onto Shell routes.
/// </summary>
public partial class ShellNavigator : INavigator
{
    public void NavigateTo(string uri)
    {
        MainThread.BeginInvokeOnMainThread(() => _ = this.NavigateToAsync(uri));
    }

    public void Back()
    {
        MainThread.BeginInvokeOnMainThread(() => _ = Shell.Current.GoToAsync(".."));
    }

    private async Task NavigateToAsync(string uri)
    {
        var route = Map(uri);
        await Shell.Current.GoToAsync(route);
    }

    public static string Map(string uri)
    {
        if (uri == "/owners")
        {
            return "//owners";
        }

        if (uri == "/settings")
        {
            return "//settings";
        }

        var ownerEdit = OwnerEditPattern().Match(uri);
        if (ownerEdit.Success)
        {
            return $"owner-edit?id={ownerEdit.Groups[1].Value}";
        }

        var ownerProfile = OwnerProfilePattern().Match(uri);
        if (ownerProfile.Success)
        {
            return $"owner?id={ownerProfile.Groups[1].Value}";
        }

        throw new NotSupportedException($"No native route is configured for '{uri}' yet.");
    }

    [GeneratedRegex("^/owners/(\\d+)/edit$")]
    private static partial Regex OwnerEditPattern();

    [GeneratedRegex("^/owners/(\\d+)$")]
    private static partial Regex OwnerProfilePattern();
}
