namespace Basemix.Shared;

/// <summary>
/// Controls how a native page refreshes its view model when the page appears.
/// </summary>
public enum PageLoadMode
{
    /// <summary>Reload on every appearance. Used by read/list/profile/statistics pages.</summary>
    Always,

    /// <summary>Load once for the lifetime of the page. Used by forms/settings with no child navigation.</summary>
    Once,

    /// <summary>
    /// Load once, then refresh related data when returning to the page without discarding a draft.
    /// Used by edit forms that navigate to child pages (litters, owners, pickers, etc.).
    /// </summary>
    OnReturnFromChild
}

public enum PageLoadAction
{
    None,
    Load,
    RefreshPreservingDraft
}

/// <summary>
/// Pure lifecycle decision logic, independent of MAUI so it can be tested on net10.0.
/// </summary>
public static class PageLifecyclePolicy
{
    public static PageLoadAction GetAction(PageLoadMode mode, bool hasLoaded) => mode switch
    {
        PageLoadMode.Always => PageLoadAction.Load,
        PageLoadMode.Once => hasLoaded ? PageLoadAction.None : PageLoadAction.Load,
        PageLoadMode.OnReturnFromChild => hasLoaded
            ? PageLoadAction.RefreshPreservingDraft
            : PageLoadAction.Load,
        _ => PageLoadAction.None
    };
}
