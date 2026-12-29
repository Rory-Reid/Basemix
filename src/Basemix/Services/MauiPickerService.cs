using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Search;
using Basemix.Search.Native;
using Basemix.Shared;
using Basemix.Shared.Native;
using Microsoft.Extensions.DependencyInjection;

namespace Basemix.Services;

public class MauiPickerService : IPickerService
{
    private readonly IServiceProvider services;

    public MauiPickerService(IServiceProvider services) => this.services = services;

    public Task<RatSearchResult?> PickRatAsync(RatPickerRequest request) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var viewModel = this.services.GetRequiredService<RatPickerViewModel>();
            viewModel.Request = request;
            await viewModel.InitializeAsync();

            var tcs = new TaskCompletionSource<RatSearchResult?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var page = new RatPickerPage(viewModel)
            {
                OnPicked = result => tcs.TrySetResult(result)
            };
            page.Disappearing += (_, _) => tcs.TrySetResult(null);

            var navigation = ModalNavigation.Create(page);
            await Shell.Current.Navigation.PushModalAsync(navigation);
            var result = await tcs.Task;
            if (Shell.Current.Navigation.ModalStack.Contains(navigation))
            {
                await Shell.Current.Navigation.PopModalAsync();
            }

            return result;
        });

    public Task<OwnerSearchResult?> PickOwnerAsync(OwnerPickerRequest request) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var viewModel = this.services.GetRequiredService<OwnerPickerViewModel>();
            viewModel.Request = request;
            await viewModel.InitializeAsync();

            var tcs = new TaskCompletionSource<OwnerSearchResult?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var page = new OwnerPickerPage(viewModel)
            {
                OnPicked = result => tcs.TrySetResult(result)
            };
            page.Disappearing += (_, _) => tcs.TrySetResult(null);

            var navigation = ModalNavigation.Create(page);
            await Shell.Current.Navigation.PushModalAsync(navigation);
            var result = await tcs.Task;
            if (Shell.Current.Navigation.ModalStack.Contains(navigation))
            {
                await Shell.Current.Navigation.PopModalAsync();
            }

            return result;
        });
}
