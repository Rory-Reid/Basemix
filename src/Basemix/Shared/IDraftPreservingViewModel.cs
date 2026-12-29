namespace Basemix.Shared;

/// <summary>
/// Implemented by edit/settings view models whose page uses <see cref="PageLoadMode.OnReturnFromChild"/>.
/// The view model owns the draft: it reloads related data from persistence while preserving the user's
/// in-progress edits.
/// </summary>
public interface IDraftPreservingViewModel
{
    Task RefreshPreservingDraftAsync();
}
