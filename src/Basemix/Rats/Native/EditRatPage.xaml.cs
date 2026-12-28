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

        var isNew = this.viewModel == null;
        if (isNew)
        {
            this.viewModel = ServiceHelper.GetRequiredService<EditRatViewModel>();
            if (long.TryParse(this.RatId, out var id))
            {
                this.viewModel.Id = id;
            }

        }
        else if (!this.reloadOnReturn)
        {
            return;
        }

        if (this.viewModel == null)
        {
            return;
        }

        this.reloadOnReturn = false;
        var draft = isNew ? null : this.viewModel.RatForm;
        this.BindingContext = null;
        await Task.Run(() => this.viewModel.InitializeAsync());

        this.Body.IsVisible = this.viewModel.RatLoaded;
        this.Missing.IsVisible = !this.viewModel.RatLoaded;
        if (!this.viewModel.RatLoaded)
        {
            return;
        }

        if (draft != null)
        {
            CopyDraft(draft, this.viewModel.RatForm);
        }

        this.loading = true;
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

        this.DeathSection.IsVisible = this.viewModel.RatForm.Dead;
        this.loading = false;

        this.RefreshPhoto();
        this.RefreshOwner();
        this.NewLitterButton.IsEnabled = !this.viewModel.DisableCreateLitter;
    }

    private static void CopyDraft(RatForm from, RatForm to)
    {
        to.Name = from.Name;
        to.DateOfBirth = from.DateOfBirth;
        to.Dead = from.Dead;
        to.DateOfDeath = from.DateOfDeath;
        to.DeathReasonId = from.DeathReasonId;
        to.Sex = from.Sex;
        to.Variety = from.Variety;
        to.Notes = from.Notes;
        to.Owned = from.Owned;
    }

    private void RefreshPhoto()
    {
        if (this.viewModel is not { RatLoaded: true })
        {
            return;
        }

        var hasPhoto = this.viewModel.Photo != null;
        this.PhotoImage.Source = PhotoHelper.ToImageSource(this.viewModel.Photo);
        this.PhotoImage.IsVisible = hasPhoto;
        this.PhotoFrame.IsVisible = hasPhoto;
        this.MissingPhotoLabel.IsVisible = this.viewModel.PhotoMissing;
        this.PhotoButton.Text = this.viewModel.Photo != null || this.viewModel.PhotoMissing ? "Replace photo" : "Add photo";
        this.RemovePhotoButton.IsVisible = this.viewModel.Photo != null || this.viewModel.PhotoMissing;
    }

    private void RefreshOwner()
    {
        if (this.viewModel is not { RatLoaded: true })
        {
            return;
        }

        var rat = this.viewModel.Rat;
        this.OwnedRow.IsVisible = rat.OwnerId == null;
        this.OwnerSection.IsVisible = !this.viewModel.RatForm.Owned || rat.OwnerId != null;
        this.OwnerLabel.Text = rat.OwnerId != null ? rat.OwnerName ?? "Unnamed Owner" : "No owner";
        this.OwnerLabel.TextColor = rat.OwnerId != null ? Color.FromArgb("#0692AA") : Color.FromArgb("#1C1C1E");
        this.RemoveOwnerButton.IsVisible = rat.OwnerId != null;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { RatLoaded: true })
        {
            await this.viewModel.SaveAndGoBack();
        }
    }

    private async void OnPhotoClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            var previousError = this.viewModel.ErrorContext.LastError;
            await this.viewModel.UploadPhoto();
            this.RefreshPhoto();
            if (!string.IsNullOrEmpty(this.viewModel.ErrorContext.LastError) &&
                this.viewModel.ErrorContext.LastError != previousError)
            {
                await ServiceHelper.GetRequiredService<IUserMessageService>()
                    .ShowErrorAsync("Could not save the photo.");
            }
        }
    }

    private async void OnRemovePhotoClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { RatLoaded: true } vm && await this.ConfirmAsync(vm.DeletePhotoPrompt))
        {
            var previousError = vm.ErrorContext.LastError;
            await vm.DeletePhoto();
            this.RefreshPhoto();
            if (!string.IsNullOrEmpty(vm.ErrorContext.LastError) && vm.ErrorContext.LastError != previousError)
            {
                await ServiceHelper.GetRequiredService<IUserMessageService>().ShowErrorAsync("Could not remove the photo.");
            }
        }
    }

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

    private async void OnRemoveOwnerClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { RatLoaded: true } vm && await this.ConfirmAsync(vm.RemoveOwnerPrompt))
        {
            await vm.RemoveOwner();
            this.RefreshOwner();
        }
    }

    private void OnOwnerTapped(object? sender, TappedEventArgs e) => this.viewModel?.OpenOwnerEdit();

    private void OnOwnedChanged(object? sender, ToggledEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.viewModel.RatForm.Owned = e.Value;
        this.RefreshOwner();
    }

    private void OnDeadChanged(object? sender, ToggledEventArgs e)
    {
        if (this.viewModel == null || this.loading)
        {
            return;
        }

        this.viewModel.RatForm.Dead = e.Value;
        this.DeathSection.IsVisible = e.Value;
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

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { RatLoaded: true } vm && await this.ConfirmAsync(vm.DeleteRatPrompt))
        {
            await vm.DeleteRat();
        }
    }


    private async void OnMissingBackClicked(object? sender, EventArgs e)
    {
        if (Shell.Current.Navigation.NavigationStack.Count > 1)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
