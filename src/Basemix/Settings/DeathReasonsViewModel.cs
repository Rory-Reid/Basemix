using System.Collections.ObjectModel;
using Basemix.Lib.Settings.Persistence;
using Basemix.Shared;

namespace Basemix.Settings;

public class DeathReasonsViewModel : ConfirmingViewModel, IInitializableViewModel
{
    private IOptionsRepository Repository { get; }

    public DeathReasonsViewModel(IOptionsRepository repository) => this.Repository = repository;

    internal bool RunListQueriesInBackground { get; set; }

    private ObservableCollection<DeathReason> reasons = new();
    private ObservableCollection<DeathReasonRow> rows = new();
    private string? newReason;
    private bool showHidden;
    private long? editingReasonId;
    private string? editingReason;
    private string? errorMessage;
    private string? statusMessage;

    public ObservableCollection<DeathReason> Reasons
    {
        get => this.reasons;
        private set => this.SetProperty(ref this.reasons, value);
    }

    public ObservableCollection<DeathReasonRow> Rows
    {
        get => this.rows;
        private set
        {
            if (this.SetProperty(ref this.rows, value))
            {
                this.OnPropertyChanged(nameof(this.ShowEmpty));
            }
        }
    }

    public bool ShowEmpty => this.Rows.Count == 0;

    public string? NewReason
    {
        get => this.newReason;
        set => this.SetProperty(ref this.newReason, value);
    }

    public bool ShowHidden
    {
        get => this.showHidden;
        set => this.SetProperty(ref this.showHidden, value);
    }

    public long? EditingReasonId
    {
        get => this.editingReasonId;
        private set => this.SetProperty(ref this.editingReasonId, value);
    }

    public string? EditingReason
    {
        get => this.editingReason;
        set => this.SetProperty(ref this.editingReason, value);
    }

    public string? ErrorMessage
    {
        get => this.errorMessage;
        private set
        {
            if (this.SetProperty(ref this.errorMessage, value))
            {
                this.OnPropertyChanged(nameof(this.ShowError));
            }
        }
    }

    public bool ShowError => !string.IsNullOrEmpty(this.ErrorMessage);

    public string? StatusMessage
    {
        get => this.statusMessage;
        private set => this.SetProperty(ref this.statusMessage, value);
    }

    public Task InitializeAsync() => this.LoadReasons();

    public async Task LoadReasons()
    {
        var showHidden = this.ShowHidden;
        var reasons = this.RunListQueriesInBackground
            ? await Task.Run(() => this.Repository.GetDeathReasons(showHidden))
            : await this.Repository.GetDeathReasons(showHidden);
        this.Reasons = new ObservableCollection<DeathReason>(reasons);
        this.Rows = new ObservableCollection<DeathReasonRow>(reasons.Select(reason => new DeathReasonRow(reason)));
    }

    public async Task SetShowHiddenAsync(bool showHidden)
    {
        if (this.ShowHidden == showHidden)
        {
            return;
        }

        this.ShowHidden = showHidden;
        await this.LoadReasons();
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
            this.ApplyHiddenChange(reason.Id, hidden: true);
            return;
        }

        this.ErrorMessage = result == HideDeathReasonResult.NotFound
            ? "That death reason no longer exists."
            : "Could not hide the death reason.";
        await this.LoadReasons();
    }

    public async Task RestoreReason(DeathReason reason)
    {
        this.ClearMessages();
        var result = await this.Repository.RestoreDeathReason(reason.Id);
        if (result == RestoreDeathReasonResult.Success)
        {
            this.StatusMessage = $"Restored \"{reason.Reason}\".";
            this.ApplyHiddenChange(reason.Id, hidden: false);
            return;
        }

        this.ErrorMessage = result == RestoreDeathReasonResult.NotFound
            ? "That death reason no longer exists."
            : "Could not restore the death reason.";
        await this.LoadReasons();
    }

    /// <summary>
    /// Applies a successful hide/restore to just the affected row instead of rebuilding the whole
    /// list for every toggle. Hiding a visible row removes it; when hidden rows are shown the row
    /// updates in place so its glyph/badge changes without a CollectionView reload.
    /// </summary>
    private void ApplyHiddenChange(long reasonId, bool hidden)
    {
        var rowIndex = -1;
        for (var i = 0; i < this.Rows.Count; i++)
        {
            if (this.Rows[i].Source.Id == reasonId)
            {
                rowIndex = i;
                break;
            }
        }

        var reasonIndex = -1;
        for (var i = 0; i < this.Reasons.Count; i++)
        {
            if (this.Reasons[i].Id == reasonId)
            {
                reasonIndex = i;
                break;
            }
        }

        var row = rowIndex >= 0 ? this.Rows[rowIndex] : null;
        var reason = row?.Source ?? (reasonIndex >= 0 ? this.Reasons[reasonIndex] : null);
        if (reason == null)
        {
            return;
        }

        var updated = reason with { Hidden = hidden };
        var removeFromVisibleList = hidden && !this.ShowHidden;
        if (rowIndex >= 0)
        {
            if (removeFromVisibleList)
            {
                this.Rows.RemoveAt(rowIndex);
                this.OnPropertyChanged(nameof(this.ShowEmpty));
            }
            else
            {
                row!.Update(updated);
            }
        }

        if (reasonIndex >= 0)
        {
            if (removeFromVisibleList)
            {
                this.Reasons.RemoveAt(reasonIndex);
            }
            else
            {
                this.Reasons[reasonIndex] = updated;
            }
        }
    }

    public ConfirmationPrompt DeleteReasonPrompt(DeathReason reason) => new(
        "Delete death reason?",
        $"This will permanently delete the custom death reason \"{reason.Reason}\". This cannot be undone.",
        "Delete reason");

    public void RequestDeleteReason(DeathReason reason)
    {
        if (reason.IsBuiltin)
        {
            return;
        }

        this.RequestConfirmation(this.DeleteReasonPrompt(reason), () => this.DeleteReason(reason));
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
