using Basemix.Shared;

namespace Basemix.Services;

public class MauiUiModeStore : IUiModeStore
{
    private const string UiModeKey = "ui_mode";

    public UiMode Get() =>
        Preferences.Default.Get(UiModeKey, "classic") == "native" ? UiMode.Native : UiMode.Classic;

    public void Set(UiMode mode) =>
        Preferences.Default.Set(UiModeKey, mode == UiMode.Native ? "native" : "classic");
}
