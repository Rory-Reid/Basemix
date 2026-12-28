using System.ComponentModel;
using Basemix.Lib.OwnerUpdates;
using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.OwnerUpdates.Native;

[QueryProperty(nameof(RatId), "id")]
public partial class OwnerUpdatesPage : ContentPage
{
    private OwnerUpdatesViewModel? viewModel;
    private OwnerUpdateIdentity? editingId;
    private DateOnly? formDate;
    private bool loadingDate;

    public OwnerUpdatesPage()
    {
        this.InitializeComponent();
    }

    public string RatId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (this.viewModel == null)
        {
            this.viewModel = ServiceHelper.GetRequiredService<OwnerUpdatesViewModel>();
            if (long.TryParse(this.RatId, out var id))
            {
                this.viewModel.RatId = id;
            }

            this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
            ConfirmationPresenter.Attach(this, this.viewModel);
        }

        await this.viewModel.InitializeAsync();
        this.BindingContext = null;
        this.BindingContext = this.viewModel;
        this.ApplyState();
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmingViewModel.PendingConfirmation) && this.viewModel?.PendingConfirmation == null)
        {
            await Task.Yield();
            this.BindingContext = null;
            this.BindingContext = this.viewModel;
            this.ApplyState();
        }
    }

    private void ApplyState()
    {
        if (this.viewModel == null)
        {
            return;
        }

        this.Missing.IsVisible = !this.viewModel.RatLoaded;
        this.Body.IsVisible = this.viewModel.RatLoaded;
        this.NoUpdatesLabel.IsVisible = this.viewModel.Updates.Count == 0;

        this.ErrorMessageLabel.Text = this.viewModel.ErrorMessage;
        this.ErrorMessageLabel.IsVisible = !string.IsNullOrEmpty(this.viewModel.ErrorMessage);
        this.StatusMessageLabel.Text = this.viewModel.StatusMessage;
        this.StatusMessageLabel.IsVisible = !string.IsNullOrEmpty(this.viewModel.StatusMessage);
    }

    private void OnDateSetChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (this.loadingDate)
        {
            return;
        }

        this.UpdateDatePicker.IsVisible = e.Value;
        this.formDate = e.Value ? DateOnly.FromDateTime(this.UpdateDatePicker.Date ?? DateTime.Today) : null;
    }

    private void OnDateSelected(object? sender, DateChangedEventArgs e)
    {
        if (this.UpdateDateSetCheckBox.IsChecked && e.NewDate is { } date)
        {
            this.formDate = DateOnly.FromDateTime(date);
        }
    }

    private async void OnSaveUpdateClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        if (this.editingId != null)
        {
            this.viewModel.EditingUpdateText = this.UpdateTextEditor.Text;
            this.viewModel.EditingUpdateDate = this.formDate;
            await this.viewModel.SaveEdit();
        }
        else
        {
            this.viewModel.NewUpdateText = this.UpdateTextEditor.Text;
            this.viewModel.NewUpdateDate = this.formDate;
            await this.viewModel.AddUpdate();
        }

        this.ResetForm();
        this.BindingContext = null;
        this.BindingContext = this.viewModel;
        this.ApplyState();
    }

    private void OnCancelEditClicked(object? sender, EventArgs e)
    {
        this.viewModel?.CancelEdit();
        this.ResetForm();
    }

    private void ResetForm()
    {
        this.editingId = null;
        this.UpdateTextEditor.Text = string.Empty;
        this.loadingDate = true;
        this.UpdateDateSetCheckBox.IsChecked = false;
        this.UpdateDatePicker.IsVisible = false;
        this.loadingDate = false;
        this.formDate = null;
        this.FormHeader.Text = "Add an update";
        this.SaveUpdateButton.Text = "Add update";
        this.CancelEditButton.IsVisible = false;
    }

    private void OnEditUpdateClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null || sender is not Button { CommandParameter: long updateId })
        {
            return;
        }

        var update = this.viewModel.Updates.FirstOrDefault(u => u.Id.Value == updateId);
        if (update == null)
        {
            return;
        }

        this.viewModel.BeginEdit(update);
        this.editingId = update.Id;
        this.UpdateTextEditor.Text = update.Text;
        this.loadingDate = true;
        this.UpdateDateSetCheckBox.IsChecked = update.Date.HasValue;
        this.UpdateDatePicker.IsVisible = update.Date.HasValue;
        this.UpdateDatePicker.Date = update.Date?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        this.loadingDate = false;
        this.formDate = update.Date;
        this.FormHeader.Text = "Edit update";
        this.SaveUpdateButton.Text = "Save update";
        this.CancelEditButton.IsVisible = true;
    }

    private void OnDeleteUpdateClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null || sender is not Button { CommandParameter: long updateId })
        {
            return;
        }

        var update = this.viewModel.Updates.FirstOrDefault(u => u.Id.Value == updateId);
        if (update != null)
        {
            this.viewModel.RequestDeleteUpdate(update);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (this.viewModel != null)
        {
            this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        }
    }
}
