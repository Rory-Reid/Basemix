using Basemix.Components;
using Basemix.Lib;
using Basemix.Lib.OwnerUpdates;
using Basemix.Lib.OwnerUpdates.Persistence;
using Microsoft.AspNetCore.Components;

namespace Basemix.Pages;

public partial class OwnerUpdates
{
    [Inject] public IOwnerUpdatesRepository UpdatesRepository { get; set; } = null!;

    [Parameter] public long RatId { get; set; }

    public bool RatLoaded { get; private set; }
    public string? RatName { get; private set; }
    public List<OwnerUpdate> Updates { get; private set; } = new();

    public string? NewUpdateText { get; set; }
    public DateOnly? NewUpdateDate { get; set; }

    public OwnerUpdateIdentity? EditingUpdateId { get; private set; }
    public string? EditingUpdateText { get; set; }
    public DateOnly? EditingUpdateDate { get; set; }

    public string? ErrorMessage { get; private set; }
    public string? StatusMessage { get; private set; }

    public ConfirmationPrompt? PendingConfirmation { get; private set; }
    private Func<Task>? pendingConfirmationAction;

    protected override Task OnParametersSetAsync() => this.LoadUpdates();

    public async Task LoadUpdates()
    {
        var result = await this.UpdatesRepository.GetUpdatesForRat(this.RatId);
        if (result.Result != GetRatOwnerUpdatesResult.Success || result.OwnerUpdates == null)
        {
            this.RatLoaded = false;
            this.RatName = null;
            this.Updates = new();
            return;
        }

        this.RatLoaded = true;
        this.RatName = result.OwnerUpdates.RatName;
        this.Updates = result.OwnerUpdates.Updates;
    }

    public async Task AddUpdate()
    {
        this.ClearMessages();
        if (string.IsNullOrWhiteSpace(this.NewUpdateText))
        {
            this.ErrorMessage = "Enter the update text.";
            return;
        }

        await OwnerUpdate.Create(this.UpdatesRepository, this.RatId, this.NewUpdateText, this.NewUpdateDate);
        this.NewUpdateText = null;
        this.NewUpdateDate = null;
        this.StatusMessage = "Update added.";
        await this.LoadUpdates();
    }

    public void BeginEdit(OwnerUpdate update)
    {
        this.ClearMessages();
        this.EditingUpdateId = update.Id;
        this.EditingUpdateText = update.Text;
        this.EditingUpdateDate = update.Date;
    }

    public void CancelEdit()
    {
        this.EditingUpdateId = null;
        this.EditingUpdateText = null;
        this.EditingUpdateDate = null;
    }

    public async Task SaveEdit()
    {
        this.ClearMessages();
        if (this.EditingUpdateId == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(this.EditingUpdateText))
        {
            this.ErrorMessage = "Enter the update text.";
            return;
        }

        var update = this.Updates.FirstOrDefault(x => x.Id == this.EditingUpdateId);
        if (update == null)
        {
            this.ErrorMessage = "That update no longer exists.";
            this.CancelEdit();
            return;
        }

        update.Text = this.EditingUpdateText;
        update.Date = this.EditingUpdateDate;
        await update.Save(this.UpdatesRepository);
        this.CancelEdit();
        this.StatusMessage = "Update saved.";
        await this.LoadUpdates();
    }

    public void RequestDeleteUpdate(OwnerUpdate update)
    {
        var when = update.Date is { } date ? $" dated {date.ToLocalizedString()}" : string.Empty;
        this.PendingConfirmation = new(
            "Delete update?",
            $"This will permanently delete this owner update{when}. This cannot be undone.",
            "Delete update");
        this.pendingConfirmationAction = () => this.DeleteUpdate(update);
    }

    public async Task DeleteUpdate(OwnerUpdate update)
    {
        this.ClearMessages();
        if (this.EditingUpdateId == update.Id)
        {
            this.CancelEdit();
        }

        await this.UpdatesRepository.DeleteUpdate(update.Id);
        this.StatusMessage = "Update deleted.";
        await this.LoadUpdates();
    }

    public async Task ConfirmPendingAction()
    {
        var action = this.pendingConfirmationAction;
        this.CancelPendingAction();
        if (action != null)
        {
            await action();
        }
    }

    public void CancelPendingAction()
    {
        this.PendingConfirmation = null;
        this.pendingConfirmationAction = null;
    }

    private void ClearMessages()
    {
        this.ErrorMessage = null;
        this.StatusMessage = null;
    }
}
