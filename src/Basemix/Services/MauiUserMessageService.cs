using Basemix.Shared;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Basemix.Shared.Native;

namespace Basemix.Services;

public class MauiUserMessageService : IUserMessageService
{
    public Task ShowSuccessAsync(string message) =>
        MainThread.InvokeOnMainThreadAsync(async () => await Toast.Make(message, ToastDuration.Short).Show());

    public Task ShowErrorAsync(string message) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var page = Shell.Current?.CurrentPage;
            if (page != null)
            {
                try
                {
                    await PageDialogs.ShowErrorAsync(page, message);
                    return;
                }
                catch
                {
                    // Page may be disappearing; fall back to a toast below.
                }
            }

            await Toast.Make(message, ToastDuration.Long).Show();
        });
}
