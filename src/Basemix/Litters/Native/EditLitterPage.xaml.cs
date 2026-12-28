using Basemix.Lib.Rats;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Litters.Native;

[QueryProperty(nameof(LitterId), "id")]
public partial class EditLitterPage : ContentPage
{
    private readonly NativePageHost<EditLitterViewModel> host;

    public EditLitterPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<EditLitterViewModel>(this, PageLoadMode.OnReturnFromChild, viewModel =>
        {
            if (long.TryParse(this.LitterId, out var id))
            {
                viewModel.Id = id;
            }
        });
    }

    public string LitterId { get; set; } = string.Empty;

    private EditLitterViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private void OnDamLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.ViewModel is { LitterLoaded: true } vm && vm.Litter.DamId is { } damId)
        {
            vm.EditRat(damId.Value);
        }
    }

    private void OnSireLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.ViewModel is { LitterLoaded: true } vm && vm.Litter.SireId is { } sireId)
        {
            vm.EditRat(sireId.Value);
        }
    }

    private async void OnRemoveDamClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var vm = this.ViewModel;
            if (vm.LitterLoaded && await this.ConfirmAsync(vm.RemoveParentPrompt(Sex.Doe)))
            {
                await vm.RemoveParent(Sex.Doe);
                await this.ShowStatusAsync();
            }
        });

    private async void OnRemoveSireClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var vm = this.ViewModel;
            if (vm.LitterLoaded && await this.ConfirmAsync(vm.RemoveParentPrompt(Sex.Buck)))
            {
                await vm.RemoveParent(Sex.Buck);
                await this.ShowStatusAsync();
            }
        });

    private async void OnAddDamClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.LitterLoaded)
            {
                await this.ViewModel.AddParent(Sex.Doe);
            }
        });

    private async void OnAddSireClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.LitterLoaded)
            {
                await this.ViewModel.AddParent(Sex.Buck);
            }
        });

    private async void OnFindDamClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.LitterLoaded)
            {
                return;
            }

            // Full-screen modal pickers trigger OnAppearing on Android/MacCatalyst when dismissed;
            // suppress the automatic refresh until the picker result has been applied below.
            using var appearanceSuppressed = this.host.SuspendAppearanceRefresh();
            var result = await this.host.GetService<IPickerService>()
                .PickRatAsync(new RatPickerRequest("Find a dam", Sex.Doe));
            if (result != null)
            {
                await this.ViewModel.AssignDam(result);
                await this.ShowStatusAsync();
            }
        });

    private async void OnFindSireClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.LitterLoaded)
            {
                return;
            }

            // Full-screen modal pickers trigger OnAppearing on Android/MacCatalyst when dismissed;
            // suppress the automatic refresh until the picker result has been applied below.
            using var appearanceSuppressed = this.host.SuspendAppearanceRefresh();
            var result = await this.host.GetService<IPickerService>()
                .PickRatAsync(new RatPickerRequest("Find a sire", Sex.Buck));
            if (result != null)
            {
                await this.ViewModel.AssignSire(result);
                await this.ShowStatusAsync();
            }
        });

    private void OnOffspringTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId)
        {
            this.ViewModel.EditOffspring(ratId);
        }
    }

    private async void OnRemoveOffspringClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var vm = this.ViewModel;
            if (sender is Button { CommandParameter: LitterOffspringItem item } &&
                vm.LitterLoaded &&
                await this.ConfirmAsync(vm.RemoveOffspringPrompt(item.Source)))
            {
                await vm.RemoveOffspring(item.Source);
                await this.ShowStatusAsync();
            }
        });

    private async void OnAddOffspringClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.LitterLoaded)
            {
                await this.ViewModel.AddOffspring();
            }
        });

    private async void OnFindOffspringClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.LitterLoaded)
            {
                return;
            }

            // Full-screen modal pickers trigger OnAppearing on Android/MacCatalyst when dismissed;
            // suppress the automatic refresh until the picker result has been applied below.
            using var appearanceSuppressed = this.host.SuspendAppearanceRefresh();
            var result = await this.host.GetService<IPickerService>()
                .PickRatAsync(new RatPickerRequest("Find a rat", IsAssignedToLitter: false));
            if (result != null)
            {
                await this.ViewModel.AddExistingOffspring(result);
                await this.ShowStatusAsync();
            }
        });

    private async void OnSaveClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.LitterLoaded)
            {
                await this.ViewModel.Save();
            }
        });

    private async void OnDeleteClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            var vm = this.ViewModel;
            if (vm.LitterLoaded && await this.ConfirmAsync(vm.DeleteLitterPrompt))
            {
                await vm.Delete();
            }
        });

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.host.GoBackAsync);

    private async Task ShowStatusAsync()
    {
        if (!string.IsNullOrEmpty(this.ViewModel.StatusMessage))
        {
            await this.host.Messages.ShowSuccessAsync(this.ViewModel.StatusMessage);
        }
    }
}
