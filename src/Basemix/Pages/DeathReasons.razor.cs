using Basemix.Components;
using Basemix.Lib.Settings.Persistence;
using Microsoft.AspNetCore.Components;

namespace Basemix.Pages;

public partial class DeathReasons
{
    [Inject] public IOptionsRepository Repository { get; set; } = null!;

    public List<DeathReason> Reasons { get; private set; } = new();
    public string? NewReason { get; set; }
    public bool ShowHidden { get; set; }
    public long? EditingReasonId { get; private set; }
    public string? EditingReason { get; set; }
    public string? ErrorMessage { get; private set; }
    public string? StatusMessage { get; private set; }

    public ConfirmationPrompt? PendingConfirmation { get; private set; }
    private Func<Task>? pendingConfirmationAction;

    protected override Task OnParametersSetAsync() => this.LoadReasons();

    public async Task LoadReasons()
    {
        this.Reasons = await this.Repository.GetDeathReasons(this.ShowHidden);
    }

    public async Task AddReason()
    {
        this.ClearMessages();
        var reason = this.NewReason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            this.ErrorMessage = "Enter a name for the death reason.";
            return;
        }

        var existing = FindDuplicate(await this.Repository.GetDeathReasons(includeHidden: true), reason);
        if (existing != null)
        {
            this.ErrorMessage = existing.Hidden
                ? "A hidden death reason with this name already exists. Show hidden reasons to restore it."
                : "A death reason with this name already exists.";
            return;
        }

        var created = await this.Repository.AddDeathReason(reason);
        this.NewReason = null;
        this.StatusMessage = $"Added \"{created.Reason}\".";
        await this.LoadReasons();
    }

    public void BeginRename(DeathReason reason)
    {
        this.ClearMessages();
        if (reason.IsBuiltin)
        {
            return;
        }

        this.EditingReasonId = reason.Id;
        this.EditingReason = reason.Reason;
    }

    public void CancelRename()
    {
        this.EditingReasonId = null;
        this.EditingReason = null;
    }

    public async Task SaveRename()
    {
        this.ClearMessages();
        if (this.EditingReasonId == null)
        {
            return;
        }

        var reason = this.EditingReason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            this.ErrorMessage = "Enter a name for the death reason.";
            return;
        }

        var existing = FindDuplicate(await this.Repository.GetDeathReasons(includeHidden: true), reason, this.EditingReasonId);
        if (existing != null)
        {
            this.ErrorMessage = existing.Hidden
                ? "A hidden death reason with this name already exists. Show hidden reasons to restore it."
                : "A death reason with this name already exists.";
            return;
        }

        var result = await this.Repository.RenameDeathReason(this.EditingReasonId.Value, reason);
        switch (result)
        {
            case RenameDeathReasonResult.Success:
                this.EditingReasonId = null;
                this.EditingReason = null;
                this.StatusMessage = $"Renamed to \"{reason}\".";
                break;
            case RenameDeathReasonResult.Builtin:
                this.ErrorMessage = "Built-in death reasons cannot be renamed.";
                break;
            case RenameDeathReasonResult.NotFound:
                this.ErrorMessage = "That death reason no longer exists.";
                break;
            default:
                this.ErrorMessage = "Could not rename the death reason.";
                break;
        }

        await this.LoadReasons();
    }

    public async Task HideReason(DeathReason reason)
    {
        this.ClearMessages();
        var result = await this.Repository.HideDeathReason(reason.Id);
        if (result == HideDeathReasonResult.Success)
        {
            this.StatusMessage = $"Hidden \"{reason.Reason}\".";
        }
        else
        {
            this.ErrorMessage = result == HideDeathReasonResult.NotFound
                ? "That death reason no longer exists."
                : "Could not hide the death reason.";
        }

        await this.LoadReasons();
    }

    public async Task RestoreReason(DeathReason reason)
    {
        this.ClearMessages();
        var result = await this.Repository.RestoreDeathReason(reason.Id);
        if (result == RestoreDeathReasonResult.Success)
        {
            this.StatusMessage = $"Restored \"{reason.Reason}\".";
        }
        else
        {
            this.ErrorMessage = result == RestoreDeathReasonResult.NotFound
                ? "That death reason no longer exists."
                : "Could not restore the death reason.";
        }

        await this.LoadReasons();
    }

    public void RequestDeleteReason(DeathReason reason)
    {
        if (reason.IsBuiltin)
        {
            return;
        }

        this.PendingConfirmation = new(
            "Delete death reason?",
            $"This will permanently delete the custom death reason \"{reason.Reason}\". This cannot be undone.",
            "Delete reason");
        this.pendingConfirmationAction = () => this.DeleteReason(reason);
    }

    public async Task DeleteReason(DeathReason reason)
    {
        this.ClearMessages();
        if (this.EditingReasonId == reason.Id)
        {
            this.CancelRename();
        }

        var result = await this.Repository.DeleteDeathReason(reason.Id);
        switch (result)
        {
            case DeleteDeathReasonResult.Success:
                this.StatusMessage = $"Deleted \"{reason.Reason}\".";
                break;
            case DeleteDeathReasonResult.Builtin:
                this.ErrorMessage = "Built-in death reasons cannot be deleted. Hide it instead.";
                break;
            case DeleteDeathReasonResult.InUse:
                this.ErrorMessage = $"\"{reason.Reason}\" is used by at least one rat and cannot be deleted. Hide it instead.";
                break;
            default:
                this.ErrorMessage = "That death reason no longer exists.";
                break;
        }

        await this.LoadReasons();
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

    private static DeathReason? FindDuplicate(IEnumerable<DeathReason> reasons, string reason, long? exceptId = null) =>
        reasons.FirstOrDefault(r =>
            r.Id != exceptId &&
            string.Equals(r.Reason.Trim(), reason, StringComparison.OrdinalIgnoreCase));
}
