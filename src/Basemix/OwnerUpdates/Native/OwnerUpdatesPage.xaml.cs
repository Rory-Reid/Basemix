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

    public OwnerUpdatesPage()
    {
        this.InitializeComponent();
        this.UpdateDateField.PropertyChanged += this.OnDateFieldPropertyChanged;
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

            ConfirmationPresenter.Attach(this, this.viewModel);
        }

        this.viewModel.PropertyChanged -= this.OnViewModelPropertyChanged;
        this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
        await Task.Run(() => this.viewModel.InitializeAsync());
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
        this.ErrorMessageCard.IsVisible = this.ErrorMessageLabel.IsVisible;

        this.StatusMessageLabel.Text = this.viewModel.StatusMessage;
        this.StatusMessageLabel.IsVisible = !string.IsNullOrEmpty(this.viewModel.StatusMessage);
        this.StatusMessageCard.IsVisible = this.StatusMessageLabel.IsVisible;
    }

    private void OnDateFieldPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NullableDateField.Date))
        {
            this.formDate = this.UpdateDateField.Date;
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

        if (string.IsNullOrEmpty(this.viewModel.ErrorMessage))
        {
            this.ResetForm();
        }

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
        this.UpdateDateField.Date = null;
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
        this.UpdateDateField.Date = update.Date;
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
