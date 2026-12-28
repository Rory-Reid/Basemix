using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Search;
using Basemix.Search.Native;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Services;

public class MauiPickerService : IPickerService
{
    public Task<RatSearchResult?> PickRatAsync(RatPickerRequest request) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var viewModel = ServiceHelper.GetRequiredService<RatPickerViewModel>();
            viewModel.Request = request;
            await viewModel.InitializeAsync();

            var tcs = new TaskCompletionSource<RatSearchResult?>();
            var page = new RatPickerPage(viewModel)
            {
                OnPicked = result => tcs.TrySetResult(result)
            };

            await Shell.Current.Navigation.PushModalAsync(ModalNavigation.Create(page));
            var result = await tcs.Task;
            await Shell.Current.Navigation.PopModalAsync();
            return result;
        });

    public Task<OwnerSearchResult?> PickOwnerAsync(OwnerPickerRequest request) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var viewModel = ServiceHelper.GetRequiredService<OwnerPickerViewModel>();
            viewModel.Request = request;
            await viewModel.InitializeAsync();

            var tcs = new TaskCompletionSource<OwnerSearchResult?>();
            var page = new OwnerPickerPage(viewModel)
            {
                OnPicked = result => tcs.TrySetResult(result)
            };

            await Shell.Current.Navigation.PushModalAsync(ModalNavigation.Create(page));
            var result = await tcs.Task;
            await Shell.Current.Navigation.PopModalAsync();
            return result;
        });
}
