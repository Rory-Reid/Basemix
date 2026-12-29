using System.Collections.ObjectModel;
using Basemix.Lib.OwnerUpdates;
using Basemix.Lib.OwnerUpdates.Persistence;
using Basemix.Shared;

namespace Basemix.OwnerUpdates;

public class OwnerUpdatesViewModel : ConfirmingViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private IOwnerUpdatesRepository UpdatesRepository { get; }
    private OwnerUpdatesDraftStore? DraftStore { get; }

    public OwnerUpdatesViewModel(IOwnerUpdatesRepository updatesRepository, OwnerUpdatesDraftStore? draftStore = null)
    {
        this.UpdatesRepository = updatesRepository;
        this.DraftStore = draftStore;
    }

    public long RatId { get; set; }

    private bool ratLoaded;
    private string? ratName;
    private List<OwnerUpdate> updates = new();
    private ObservableCollection<OwnerUpdateListItem> updateItems = new();
    private string? newUpdateText;
    private DateOnly? newUpdateDate;
    private OwnerUpdateIdentity? editingUpdateId;
    private string? editingUpdateText;
    private DateOnly? editingUpdateDate;
    private string? errorMessage;
    private string? statusMessage;
    private bool restoringDraft;

    public bool RatLoaded
    {
        get => this.ratLoaded;
        private set
        {
            if (this.SetProperty(ref this.ratLoaded, value))
            {
                this.OnPropertyChanged(nameof(this.ShowUpdatesContent));
                this.OnPropertyChanged(nameof(this.ShowRatNotFound));
            }
        }
    }

    public bool ShowUpdatesContent => this.HasCompletedLoad && !this.IsLoading && this.RatLoaded;
    public bool ShowRatNotFound => this.HasCompletedLoad && !this.IsLoading && !this.RatLoaded;

    protected override void OnPageLoadStateChanged()
    {
        this.OnPropertyChanged(nameof(this.ShowUpdatesContent));
        this.OnPropertyChanged(nameof(this.ShowRatNotFound));
    }

    public string? RatName
    {
        get => this.ratName;
        private set
        {
            if (this.SetProperty(ref this.ratName, value))
            {
                this.OnPropertyChanged(nameof(this.RatDisplayName));
            }
        }
    }

    public string RatDisplayName =>
        string.IsNullOrWhiteSpace(this.RatName) ? "Unnamed rat" : this.RatName.Trim();

    public List<OwnerUpdate> Updates
    {
        get => this.updates;
        private set => this.SetProperty(ref this.updates, value);
    }

    public ObservableCollection<OwnerUpdateListItem> UpdateItems
    {
        get => this.updateItems;
        private set
        {
            if (this.SetProperty(ref this.updateItems, value))
            {
                this.OnPropertyChanged(nameof(this.ShowNoUpdates));
            }
        }
    }

    public bool ShowNoUpdates => this.UpdateItems.Count == 0;

    public string? NewUpdateText
    {
        get => this.newUpdateText;
        set
        {
            if (this.SetProperty(ref this.newUpdateText, value))
            {
                if (!this.IsEditing)
                {
                    this.OnPropertyChanged(nameof(this.FormText));
                }

                this.SaveDraft();
            }
        }
    }

    public DateOnly? NewUpdateDate
    {
        get => this.newUpdateDate;
        set
        {
            if (this.SetProperty(ref this.newUpdateDate, value))
            {
                if (!this.IsEditing)
                {
                    this.OnPropertyChanged(nameof(this.FormDate));
                }

                this.SaveDraft();
            }
        }
    }

    public OwnerUpdateIdentity? EditingUpdateId
    {
        get => this.editingUpdateId;
        private set
        {
            if (!this.SetProperty(ref this.editingUpdateId, value))
            {
                return;
            }

            this.OnPropertyChanged(nameof(this.IsEditing));
            this.OnPropertyChanged(nameof(this.FormHeader));
            this.OnPropertyChanged(nameof(this.SaveButtonText));
            this.OnPropertyChanged(nameof(this.ShowCancelEdit));
            this.OnPropertyChanged(nameof(this.FormText));
            this.OnPropertyChanged(nameof(this.FormDate));
            this.SaveDraft();
        }
    }

    public string? EditingUpdateText
    {
        get => this.editingUpdateText;
        set
        {
            if (this.SetProperty(ref this.editingUpdateText, value))
            {
                if (this.IsEditing)
                {
                    this.OnPropertyChanged(nameof(this.FormText));
                }

                this.SaveDraft();
            }
        }
    }

    public DateOnly? EditingUpdateDate
    {
        get => this.editingUpdateDate;
        set
        {
            if (this.SetProperty(ref this.editingUpdateDate, value))
            {
                if (this.IsEditing)
                {
                    this.OnPropertyChanged(nameof(this.FormDate));
                }

                this.SaveDraft();
            }
        }
    }

    public bool IsEditing => this.EditingUpdateId != null;
    public string FormHeader => this.IsEditing ? "Edit update" : "Add an update";
    public string SaveButtonText => this.IsEditing ? "Save update" : "Add update";
    public bool ShowCancelEdit => this.IsEditing;

    public string? FormText
    {
        get => this.IsEditing ? this.EditingUpdateText : this.NewUpdateText;
        set
        {
            if (this.IsEditing)
            {
                this.EditingUpdateText = value;
            }
            else
            {
                this.NewUpdateText = value;
            }
        }
    }

    public DateOnly? FormDate
    {
        get => this.IsEditing ? this.EditingUpdateDate : this.NewUpdateDate;
        set
        {
            if (this.IsEditing)
            {
                this.EditingUpdateDate = value;
            }
            else
            {
                this.NewUpdateDate = value;
            }
        }
    }

    public string? ErrorMessage
    {
        get => this.errorMessage;
        private set
        {
            if (this.SetProperty(ref this.errorMessage, value))
            {
                this.OnPropertyChanged(nameof(this.HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(this.ErrorMessage);

    public string? StatusMessage
    {
        get => this.statusMessage;
        private set => this.SetProperty(ref this.statusMessage, value);
    }

    public async Task InitializeAsync()
    {
        await this.LoadUpdates();
        this.RestoreDraft();
    }

    /// <summary>
    /// Refreshes the persisted updates list while keeping any in-progress add/edit form text and
    /// date untouched (the form state fields are not reset by <see cref="LoadUpdates"/>).
    /// </summary>
    public Task RefreshPreservingDraftAsync() => this.LoadUpdates();

    private void RestoreDraft()
    {
        if (this.restoringDraft || this.DraftStore == null || !this.RatLoaded ||
            !this.DraftStore.TryGet(this.RatId, out var draft))
        {
            return;
        }

        this.restoringDraft = true;
        try
        {
            var editingUpdate = draft.EditingUpdateId == null
                ? null
                : this.Updates.FirstOrDefault(update => update.Id == draft.EditingUpdateId);
            if (editingUpdate != null)
            {
                this.EditingUpdateId = editingUpdate.Id;
                this.EditingUpdateText = draft.EditingUpdateText;
                this.EditingUpdateDate = draft.EditingUpdateDate;
            }
            else
            {
                this.NewUpdateText = draft.NewUpdateText;
                this.NewUpdateDate = draft.NewUpdateDate;
            }
        }
        finally
        {
            this.restoringDraft = false;
        }
    }

    private void SaveDraft()
    {
        if (this.restoringDraft || this.DraftStore == null || !this.RatLoaded)
        {
            return;
        }

        var draft = new OwnerUpdatesDraft(
            this.NewUpdateText,
            this.NewUpdateDate,
            this.EditingUpdateId,
            this.EditingUpdateText,
            this.EditingUpdateDate);
        if (string.IsNullOrEmpty(draft.NewUpdateText) && draft.NewUpdateDate == null &&
            draft.EditingUpdateId == null && string.IsNullOrEmpty(draft.EditingUpdateText) &&
            draft.EditingUpdateDate == null)
        {
            this.DraftStore.Clear(this.RatId);
        }
        else
        {
            this.DraftStore.Save(this.RatId, draft);
        }
    }

    public async Task LoadUpdates()
    {
        var result = await this.UpdatesRepository.GetUpdatesForRat(this.RatId);
        if (result.Result != GetRatOwnerUpdatesResult.Success || result.OwnerUpdates == null)
        {
            this.RatLoaded = false;
            this.RatName = null;
            this.Updates = new();
            this.UpdateItems = new ObservableCollection<OwnerUpdateListItem>();
            return;
        }

        this.RatName = result.OwnerUpdates.RatName;
        this.Updates = result.OwnerUpdates.Updates;
        this.UpdateItems = new ObservableCollection<OwnerUpdateListItem>(
            result.OwnerUpdates.Updates.Select(update => new OwnerUpdateListItem(update)));
        this.RatLoaded = true;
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

    public Task SaveForm() => this.IsEditing ? this.SaveEdit() : this.AddUpdate();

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

    public ConfirmationPrompt DeleteUpdatePrompt(OwnerUpdate update)
    {
        var when = update.Date is { } date ? $" dated {DateDisplay.FormatDate(date)}" : string.Empty;
        return new ConfirmationPrompt(
            "Delete update?",
            $"This will permanently delete this owner update{when}. This cannot be undone.",
            "Delete update");
    }

    public void RequestDeleteUpdate(OwnerUpdate update) =>
        this.RequestConfirmation(this.DeleteUpdatePrompt(update), () => this.DeleteUpdate(update));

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

    private void ClearMessages()
    {
        this.ErrorMessage = null;
        this.StatusMessage = null;
    }
}
