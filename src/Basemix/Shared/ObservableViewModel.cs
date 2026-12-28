using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
#if HAS_MAUI
using Microsoft.Maui.ApplicationModel;
#endif

namespace Basemix.Shared;

/// <summary>
/// Shared observable base for view models hosted by both Blazor and native MAUI pages.
/// On MAUI, notifications raised while background loading work is running are marshalled
/// back to the UI thread so bindings never update platform controls off-thread.
/// </summary>
public abstract class ObservableViewModel : ObservableObject
{
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
#if HAS_MAUI
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(() => base.OnPropertyChanged(e));
            return;
        }
#endif
        base.OnPropertyChanged(e);
    }
}
