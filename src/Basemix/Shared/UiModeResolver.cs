namespace Basemix.Shared;

public static class UiModeResolver
{
    public const string OverrideEnvVar = "BASEMIX_UI";

    public static UiMode Resolve(IUiModeStore store, string? overrideValue = null)
    {
        if (!string.IsNullOrWhiteSpace(overrideValue) &&
            Enum.TryParse<UiMode>(overrideValue.Trim(), ignoreCase: true, out var mode))
        {
            return mode;
        }

        return store.Get();
    }
}
