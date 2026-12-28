using System.ComponentModel;
using Basemix.Lib.Litters;
using Basemix.Lib.Rats;
using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Litters.Native;

[QueryProperty(nameof(LitterId), "id")]
public partial class EditLitterPage : ContentPage
{
    private EditLitterViewModel? viewModel;
    private bool loading;
    private bool reloadOnReturn;

    public EditLitterPage()
    {
        this.InitializeComponent();
    }

    public string LitterId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<EditLitterViewModel>();
            if (long.TryParse(this.LitterId, out var id))
            {
                this.viewModel.Id = id;
            }

            this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
            ConfirmationPresenter.Attach(this, this.viewModel);
            await this.Load();
        }
        else if (this.reloadOnReturn)
        {
            this.reloadOnReturn = false;
            await this.viewModel.InitializeAsync();
            this.BindingContext = null;
            this.BindingContext = this.viewModel;
            this.RefreshParents();
        }
    }

    private async Task Load()
    {
        if (this.viewModel == null)
        {
            return;
        }

        await this.viewModel.InitializeAsync();
        this.loading = true;
        this.BindingContext = this.viewModel;

        var litter = this.viewModel.Litter;
        this.PairingSetCheckBox.IsChecked = litter.DateOfPairing.HasValue;
        this.PairingPicker.Date = litter.DateOfPairing?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        this.PairingPicker.IsVisible = this.PairingSetCheckBox.IsChecked;
        this.BirthSetCheckBox.IsChecked = litter.DateOfBirth.HasValue;
        this.BirthPicker.Date = litter.DateOfBirth?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        this.BirthPicker.IsVisible = this.BirthSetCheckBox.IsChecked;
        this.StillbornEntry.Text = litter.Stillborn.ToString();
        this.loading = false;

        this.RefreshParents();
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmingViewModel.PendingConfirmation) && this.viewModel?.PendingConfirmation == null)
        {
            await Task.Yield();
            this.BindingContext = null;
            this.BindingContext = this.viewModel;
            this.RefreshParents();
        }
    }

    private void RefreshParents()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var vm = this.viewModel;
        var litter = vm.Litter;

        this.DamLabel.IsVisible = vm.HasDam;
        this.DamLabel.Text = litter.DamName ?? "Unnamed Dam";
        this.RemoveDamButton.IsVisible = vm.HasDam;
        this.DamActions.IsVisible = !vm.HasDam;

        this.SireLabel.IsVisible = vm.HasSire;
        this.SireLabel.Text = litter.SireName ?? "Unnamed Sire";
        this.RemoveSireButton.IsVisible = vm.HasSire;
        this.SireActions.IsVisible = !vm.HasSire;
    }

    private void OnDamLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.viewModel?.Litter.DamId != null)
        {
            this.viewModel.EditRat(this.viewModel.Litter.DamId.Value);
        }
    }

    private void OnSireLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.viewModel?.Litter.SireId != null)
        {
            this.viewModel.EditRat(this.viewModel.Litter.SireId.Value);
        }
    }

    private void OnRemoveDamClicked(object? sender, EventArgs e) => this.viewModel?.RequestRemoveParent(Sex.Doe);

    private void OnRemoveSireClicked(object? sender, EventArgs e) => this.viewModel?.RequestRemoveParent(Sex.Buck);

    private async void OnAddDamClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            this.reloadOnReturn = true;
            await this.viewModel.AddParent(Sex.Doe);
        }
    }

    private async void OnAddSireClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            this.reloadOnReturn = true;
            await this.viewModel.AddParent(Sex.Buck);
        }
    }

    private async void OnFindDamClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var result = await ServiceHelper.GetRequiredService<IPickerService>()
            .PickRatAsync(new RatPickerRequest("Find a dam", Sex.Doe));
        if (result != null)
        {
            await this.viewModel.AssignDam(result);
            this.RefreshParents();
        }
    }

    private async void OnFindSireClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var result = await ServiceHelper.GetRequiredService<IPickerService>()
            .PickRatAsync(new RatPickerRequest("Find a sire", Sex.Buck));
        if (result != null)
        {
            await this.viewModel.AssignSire(result);
            this.RefreshParents();
        }
    }

    private void OnPairingSetChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.PairingPicker.IsVisible = e.Value;
        this.viewModel.Litter.DateOfPairing = e.Value
            ? DateOnly.FromDateTime(this.PairingPicker.Date ?? DateTime.Today)
            : null;
    }

    private void OnPairingSelected(object? sender, DateChangedEventArgs e)
    {
        if (this.viewModel != null && this.PairingSetCheckBox.IsChecked && e.NewDate is { } date)
        {
            this.viewModel.Litter.DateOfPairing = DateOnly.FromDateTime(date);
        }
    }

    private void OnBirthSetChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.BirthPicker.IsVisible = e.Value;
        this.viewModel.Litter.DateOfBirth = e.Value
            ? DateOnly.FromDateTime(this.BirthPicker.Date ?? DateTime.Today)
            : null;
    }

    private void OnBirthSelected(object? sender, DateChangedEventArgs e)
    {
        if (this.viewModel != null && this.BirthSetCheckBox.IsChecked && e.NewDate is { } date)
        {
            this.viewModel.Litter.DateOfBirth = DateOnly.FromDateTime(date);
        }
    }

    private void OnOffspringTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId && this.viewModel != null)
        {
            this.reloadOnReturn = true;
            this.viewModel.EditOffspring(ratId);
        }
    }

    private void OnRemoveOffspringClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Offspring rat })
        {
            this.viewModel?.RequestRemoveOffspring(rat);
        }
    }

    private async void OnAddOffspringClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            this.reloadOnReturn = true;
            await this.viewModel.AddOffspring();
        }
    }

    private async void OnFindOffspringClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var result = await ServiceHelper.GetRequiredService<IPickerService>()
            .PickRatAsync(new RatPickerRequest("Find a rat", IsAssignedToLitter: false));
        if (result != null)
        {
            await this.viewModel.AddExistingOffspring(result);
            this.BindingContext = null;
            this.BindingContext = this.viewModel;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        if (int.TryParse(this.StillbornEntry.Text, out var stillborn))
        {
            this.viewModel.Litter.Stillborn = stillborn;
        }

        await this.viewModel.Save();
    }

    private void OnDeleteClicked(object? sender, EventArgs e) => this.viewModel?.RequestDeleteLitter();

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
    }
}
