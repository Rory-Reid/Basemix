using Basemix.Shared;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace Basemix.Services;

public class MauiUserMessageService : IUserMessageService
{
    public Task ShowSuccessAsync(string message) =>
        MainThread.InvokeOnMainThreadAsync(async () => await Toast.Make(message, ToastDuration.Short).Show());

    public Task ShowErrorAsync(string message) =>
        MainThread.InvokeOnMainThreadAsync(async () => await Toast.Make(message, ToastDuration.Long).Show());
}
