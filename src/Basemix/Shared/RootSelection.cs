namespace Basemix.Shared;

public record RootSelectionResult(UiMode Mode, bool RevertFromFailedNativeLaunch);

public static class RootSelection
{
    public static RootSelectionResult Resolve(IUiModeStore store, string? envOverride, bool pendingNativeLaunch)
    {
        var mode = UiModeResolver.Resolve(store, envOverride);
        if (mode == UiMode.Native && pendingNativeLaunch)
        {
            return new RootSelectionResult(UiMode.Classic, true);
        }

        return new RootSelectionResult(mode, false);
    }
}
