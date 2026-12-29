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
/// <remarks>
/// Only scalar <see cref="System.ComponentModel.INotifyPropertyChanged"/> notifications are
/// marshalled. Convention: bound collections must be replaced with a new collection instance when
/// updated from background loads, never mutated in place off the UI thread, because
/// <c>CollectionChanged</c> would otherwise be raised on the background thread.
/// </remarks>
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
