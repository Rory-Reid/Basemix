using System.ComponentModel;
using Basemix.Shared;

namespace Basemix.Shared.Native;

/// <summary>
/// Shows a native alert whenever a <see cref="ConfirmingViewModel"/> requests confirmation.
/// </summary>
public static class ConfirmationPresenter
{
    public static void Attach(Page page, ConfirmingViewModel viewModel)
    {
        viewModel.PropertyChanged += OnPropertyChanged;

        async void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(ConfirmingViewModel.PendingConfirmation))
            {
                return;
            }

            var prompt = viewModel.PendingConfirmation;
            if (prompt == null)
            {
                return;
            }

            var confirmed = await page.DisplayAlertAsync(
                prompt.Title,
                prompt.Message,
                prompt.ConfirmText,
                prompt.CancelText);

            if (confirmed)
            {
                await viewModel.ConfirmPendingAction();
            }
            else
            {
                viewModel.CancelPendingAction();
            }
        }
    }
}
