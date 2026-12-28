using System.ComponentModel;
using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Rats.Native;

[QueryProperty(nameof(RatId), "id")]
public partial class EditRatPage : ContentPage
{
    private static readonly string[] SexOptions = { "-", "Buck", "Doe" };

    private EditRatViewModel? viewModel;
    private bool loading;
    private bool reloadOnReturn;

    public EditRatPage()
    {
        this.InitializeComponent();
    }

    public string RatId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel != null && !this.reloadOnReturn)
        {
            return;
        }

        var isReload = this.viewModel != null;
        if (!isReload)
        {
            this.viewModel = ServiceHelper.GetRequiredService<EditRatViewModel>();
            if (long.TryParse(this.RatId, out var id))
            {
                this.viewModel.Id = id;
            }

            this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
            ConfirmationPresenter.Attach(this, this.viewModel);
        }
        else
        {
            this.reloadOnReturn = false;
        }

        if (this.viewModel == null)
        {
            return;
        }

        await this.viewModel.InitializeAsync();

        this.loading = true;
        this.BindingContext = null;
        this.BindingContext = this.viewModel;

        this.SexPicker.ItemsSource = SexOptions;
        this.SexPicker.SelectedIndex = this.viewModel.RatForm.Sex switch
        {
            "Buck" => 1,
            "Doe" => 2,
            _ => 0
        };

        var reasons = this.viewModel.DeathReasonOptions;
        var reasonLabels = new List<string> { "-" };
        reasonLabels.AddRange(reasons.Select(r => r.Reason));
        this.DeathReasonPicker.ItemsSource = reasonLabels;
        var reasonIndex = this.viewModel.RatForm.DeathReasonId == null
            ? 0
            : reasons.FindIndex(r => r.Id == this.viewModel.RatForm.DeathReasonId) + 1;
        this.DeathReasonPicker.SelectedIndex = Math.Max(0, reasonIndex);

        this.DobSetCheckBox.IsChecked = this.viewModel.RatForm.DateOfBirth.HasValue;
        this.DobPicker.Date = this.viewModel.RatForm.DateOfBirth?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        this.DobPicker.IsVisible = this.DobSetCheckBox.IsChecked;

        this.DodSetCheckBox.IsChecked = this.viewModel.RatForm.DateOfDeath.HasValue;
        this.DodPicker.Date = this.viewModel.RatForm.DateOfDeath?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        this.DodPicker.IsVisible = this.DodSetCheckBox.IsChecked;
        this.DeathSection.IsVisible = this.viewModel.RatForm.Dead;

        this.loading = false;

        this.RefreshPhoto();
        this.RefreshOwner();
        this.NewLitterButton.IsEnabled = !this.viewModel.DisableCreateLitter;
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmingViewModel.PendingConfirmation) && this.viewModel?.PendingConfirmation == null)
        {
            await Task.Yield();
            this.RefreshPhoto();
            this.RefreshOwner();
        }
    }

    private void RefreshPhoto()
    {
        if (this.viewModel == null)
        {
            return;
        }

        this.PhotoImage.Source = PhotoHelper.ToImageSource(this.viewModel.Photo);
        this.PhotoImage.IsVisible = this.viewModel.Photo != null;
        this.MissingPhotoLabel.IsVisible = this.viewModel.PhotoMissing;
        this.PhotoButton.Text = this.viewModel.Photo != null || this.viewModel.PhotoMissing ? "Replace photo" : "Add photo";
        this.RemovePhotoButton.IsVisible = this.viewModel.Photo != null || this.viewModel.PhotoMissing;
    }

    private void RefreshOwner()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var rat = this.viewModel.Rat;
        this.OwnedRow.IsVisible = rat.OwnerId == null;
        this.OwnerSection.IsVisible = !this.viewModel.RatForm.Owned || rat.OwnerId != null;
        this.OwnerLabel.Text = rat.OwnerId != null ? rat.OwnerName ?? "Unnamed Owner" : "No owner";
        this.RemoveOwnerButton.IsVisible = rat.OwnerId != null;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.SaveAndGoBack();
        }
    }

    private async void OnPhotoClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.UploadPhoto();
            this.RefreshPhoto();
        }
    }

    private void OnRemovePhotoClicked(object? sender, EventArgs e) => this.viewModel?.RequestDeletePhoto();

    private async void OnFindOwnerClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var picker = ServiceHelper.GetRequiredService<IPickerService>();
        var result = await picker.PickOwnerAsync(new OwnerPickerRequest());
        if (result != null)
        {
            await this.viewModel.SetOwnerResult(result);
            this.RefreshOwner();
        }
    }

    private async void OnAddOwnerClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            this.reloadOnReturn = true;
            await this.viewModel.AddOwner();
        }
    }

    private void OnRemoveOwnerClicked(object? sender, EventArgs e) => this.viewModel?.RequestRemoveOwner();

    private void OnOwnedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.loading || sender is not CheckBox { IsChecked: var owned })
        {
            return;
        }

        this.viewModel.RatForm.Owned = owned;
        this.RefreshOwner();
    }

    private void OnDobSetChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.DobPicker.IsVisible = e.Value;
        this.viewModel.RatForm.DateOfBirth = e.Value
            ? DateOnly.FromDateTime(this.DobPicker.Date ?? DateTime.Today)
            : null;
    }

    private void OnDobSelected(object? sender, DateChangedEventArgs e)
    {
        if (this.viewModel != null && this.DobSetCheckBox.IsChecked && e.NewDate is { } date)
        {
            this.viewModel.RatForm.DateOfBirth = DateOnly.FromDateTime(date);
        }
    }

    private async void OnDeadChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.viewModel.RatForm.Dead = e.Value;
        this.DeathSection.IsVisible = e.Value;
        await Task.CompletedTask;
    }

    private void OnDodSetChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.DodPicker.IsVisible = e.Value;
        this.viewModel.RatForm.DateOfDeath = e.Value
            ? DateOnly.FromDateTime(this.DodPicker.Date ?? DateTime.Today)
            : null;
    }

    private void OnDodSelected(object? sender, DateChangedEventArgs e)
    {
        if (this.viewModel != null && this.DodSetCheckBox.IsChecked && e.NewDate is { } date)
        {
            this.viewModel.RatForm.DateOfDeath = DateOnly.FromDateTime(date);
        }
    }

    private void OnDeathReasonChanged(object? sender, EventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        var index = this.DeathReasonPicker.SelectedIndex;
        this.viewModel.RatForm.DeathReasonId = index <= 0 ? null : this.viewModel.DeathReasonOptions[index - 1].Id;
    }

    private void OnSexChanged(object? sender, EventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        var index = this.SexPicker.SelectedIndex;
        this.viewModel.RatForm.Sex = index >= 0 && index < SexOptions.Length ? SexOptions[index] : "-";
        this.NewLitterButton.IsEnabled = !this.viewModel.DisableCreateLitter;
    }

    private async void OnNewLitterClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            this.reloadOnReturn = true;
            await this.viewModel.NewLitter();
        }
    }

    private void OnLitterTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long id)
        {
            this.reloadOnReturn = true;
            this.viewModel?.EditLitter(id);
        }
    }

    private void OnDeleteClicked(object? sender, EventArgs e) => this.viewModel?.RequestDeleteRat();

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (this.viewModel != null)
        {
            this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        }
    }
}
