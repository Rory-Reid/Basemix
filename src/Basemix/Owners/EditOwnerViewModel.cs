using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;

namespace Basemix.Owners;

public class EditOwnerViewModel : ConfirmingViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private IOwnersRepository Repository { get; }
    private INavigator Nav { get; }

    public EditOwnerViewModel(IOwnersRepository repository, INavigator nav)
    {
        this.Repository = repository;
        this.Nav = nav;
    }

    public long Id { get; set; }

    private bool ownerLoaded;
    private Owner owner = null!;

    public bool OwnerLoaded
    {
        get => this.ownerLoaded;
        private set
        {
            if (this.SetProperty(ref this.ownerLoaded, value))
            {
                this.OnPropertyChanged(nameof(this.ShowOwnerContent));
                this.OnPropertyChanged(nameof(this.ShowOwnerNotFound));
            }
        }
    }

    public bool ShowOwnerContent => this.HasCompletedLoad && !this.IsLoading && this.OwnerLoaded;
    public bool ShowOwnerNotFound => this.HasCompletedLoad && !this.IsLoading && !this.OwnerLoaded;

    protected override void OnPageLoadStateChanged()
    {
        this.OnPropertyChanged(nameof(this.ShowOwnerContent));
        this.OnPropertyChanged(nameof(this.ShowOwnerNotFound));
    }

    public Owner Owner
    {
        get => this.owner;
        private set => this.SetProperty(ref this.owner, value);
    }

    /// <summary>
    /// Observable form surface for native bindings. Wraps the loaded owner so the classic Razor
    /// contract (<see cref="Owner"/>) and native bindings share one in-progress draft.
    /// </summary>
    public OwnerForm OwnerForm { get; } = new();

    public async Task InitializeAsync()
    {
        var owner = await this.Repository.GetOwner(this.Id);
        if (owner == null)
        {
            this.OwnerLoaded = false;
            this.Owner = null!;
            this.OwnerForm.Bind(null);
            return;
        }

        this.Owner = owner;
        this.OwnerForm.Bind(owner);
        this.OwnerLoaded = true;
    }

    /// <summary>
    /// Reloads the persisted owner after a child navigation while keeping the user's in-progress edits.
    /// </summary>
    public async Task RefreshPreservingDraftAsync()
    {
        var draft = this.OwnerLoaded ? EditOwnerDraft.Capture(this.OwnerForm) : null;
        await this.InitializeAsync();
        if (draft == null || !this.OwnerLoaded)
        {
            return;
        }

        draft.ApplyTo(this.OwnerForm);
    }

    public async Task SaveAndGoBack()
    {
        if (!this.OwnerLoaded)
        {
            return;
        }

        await this.Owner.Save(this.Repository);
        await this.Nav.BackAsync();
    }

    public ConfirmationPrompt DeletePrompt
    {
        get
        {
            var name = string.IsNullOrWhiteSpace(this.Owner?.Name)
                ? "this owner"
                : $"\"{this.Owner.Name}\"";
            return new ConfirmationPrompt(
                "Delete owner?",
                $"This will permanently delete {name}. Any rats owned by them will be kept but will no " +
                "longer have an owner. This cannot be undone.",
                "Delete owner");
        }
    }

    public void RequestDelete() => this.RequestConfirmation(this.DeletePrompt, this.Delete);

    public async Task Delete()
    {
        if (!this.OwnerLoaded)
        {
            return;
        }

        await this.Repository.DeleteOwner(this.Owner.Id);
        await this.Nav.NavigateToAsync("/owners");
    }

    private sealed record EditOwnerDraft(string? Name, string? Email, string? Phone, string? Notes)
    {
        public static EditOwnerDraft Capture(OwnerForm form) =>
            new(form.Name, form.Email, form.Phone, form.Notes);

        public void ApplyTo(OwnerForm form)
        {
            form.Name = this.Name;
            form.Email = this.Email;
            form.Phone = this.Phone;
            form.Notes = this.Notes;
        }
    }
}

public class OwnerForm : ObservableViewModel
{
    private Owner? owner;

    public void Bind(Owner? owner)
    {
        this.owner = owner;
        this.OnPropertyChanged(nameof(this.Name));
        this.OnPropertyChanged(nameof(this.Email));
        this.OnPropertyChanged(nameof(this.Phone));
        this.OnPropertyChanged(nameof(this.Notes));
    }

    public string? Name
    {
        get => this.owner?.Name;
        set
        {
            if (this.owner == null || this.owner.Name == value)
            {
                return;
            }

            this.owner.Name = value;
            this.OnPropertyChanged();
        }
    }

    public string? Email
    {
        get => this.owner?.Email;
        set
        {
            if (this.owner == null || this.owner.Email == value)
            {
                return;
            }

            this.owner.Email = value;
            this.OnPropertyChanged();
        }
    }

    public string? Phone
    {
        get => this.owner?.Phone;
        set
        {
            if (this.owner == null || this.owner.Phone == value)
            {
                return;
            }

            this.owner.Phone = value;
            this.OnPropertyChanged();
        }
    }

    public string? Notes
    {
        get => this.owner?.Notes;
        set
        {
            if (this.owner == null || this.owner.Notes == value)
            {
                return;
            }

            this.owner.Notes = value;
            this.OnPropertyChanged();
        }
    }
}
