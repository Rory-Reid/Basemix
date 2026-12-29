using System.Collections.ObjectModel;
using System.ComponentModel;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Media;
using Basemix.Lib.Media.Persistence;
using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Shared;

namespace Basemix.Rats;

public class EditRatViewModel : ConfirmingViewModel, IInitializableViewModel, IDraftPreservingViewModel
{
    private IRatsRepository Repository { get; }
    private ILittersRepository LittersRepository { get; }
    private IOwnersRepository OwnersRepository { get; }
    private IOptionsRepository OptionsRepository { get; }
    private IProfileRepository ProfileRepository { get; }
    private IMediaRepository MediaRepository { get; }
    private IPhotoPicker PhotoPicker { get; }
    private ErrorContext ErrorContext { get; }
    private INavigator Nav { get; }

    private bool ratLoaded;
    private Rat rat = null!;
    private RatForm ratForm = new();
    private RatPhoto? photo;
    private bool photoMissing;
    private string? photoErrorMessage;
    private bool showOwnerSearch;
    private string? ownerSearchTerm;
    private ObservableCollection<OwnerSearchResult> ownerSearchResults = new();
    private List<DeathReason> deathReasonOptions = new();
    private ObservableCollection<string> deathReasonPickerOptions = new() { "-" };
    private ObservableCollection<RatLitterSummary> litterSummaries = new();

    public EditRatViewModel(
        IRatsRepository repository,
        ILittersRepository littersRepository,
        IOwnersRepository ownersRepository,
        IOptionsRepository optionsRepository,
        IProfileRepository profileRepository,
        IMediaRepository mediaRepository,
        IPhotoPicker photoPicker,
        ErrorContext errorContext,
        INavigator nav)
    {
        this.Repository = repository;
        this.LittersRepository = littersRepository;
        this.OwnersRepository = ownersRepository;
        this.OptionsRepository = optionsRepository;
        this.ProfileRepository = profileRepository;
        this.MediaRepository = mediaRepository;
        this.PhotoPicker = photoPicker;
        this.ErrorContext = errorContext;
        this.Nav = nav;
        this.ratForm.PropertyChanged += this.OnRatFormPropertyChanged;
    }

    public long Id { get; set; }

    public bool RatLoaded
    {
        get => this.ratLoaded;
        private set
        {
            if (this.SetProperty(ref this.ratLoaded, value))
            {
                this.OnPropertyChanged(nameof(this.ShowRatContent));
                this.OnPropertyChanged(nameof(this.ShowRatNotFound));
                this.OnPropertyChanged(nameof(this.ShowOwnedRow));
                this.OnPropertyChanged(nameof(this.ShowOwnerSection));
                this.OnPropertyChanged(nameof(this.ShowNoLitters));
            }
        }
    }

    public Rat Rat
    {
        get => this.rat;
        private set => this.SetProperty(ref this.rat, value);
    }

    public RatForm RatForm
    {
        get => this.ratForm;
        private set
        {
            if (ReferenceEquals(this.ratForm, value))
            {
                return;
            }

            this.ratForm.PropertyChanged -= this.OnRatFormPropertyChanged;
            this.SetProperty(ref this.ratForm, value);
            value.PropertyChanged += this.OnRatFormPropertyChanged;
            this.NotifyFormDerivedProperties();
        }
    }

    public RatPhoto? Photo
    {
        get => this.photo;
        private set
        {
            if (this.SetProperty(ref this.photo, value))
            {
                this.NotifyPhotoPresentationChanged();
            }
        }
    }

    public bool PhotoMissing
    {
        get => this.photoMissing;
        private set
        {
            if (this.SetProperty(ref this.photoMissing, value))
            {
                this.NotifyPhotoPresentationChanged();
            }
        }
    }

    public bool ShowOwnerSearch
    {
        get => this.showOwnerSearch;
        set => this.SetProperty(ref this.showOwnerSearch, value);
    }

    public string? OwnerSearchTerm
    {
        get => this.ownerSearchTerm;
        set => this.SetProperty(ref this.ownerSearchTerm, value);
    }

    public ObservableCollection<OwnerSearchResult> OwnerSearchResults
    {
        get => this.ownerSearchResults;
        set => this.SetProperty(ref this.ownerSearchResults, value);
    }

    public ObservableCollection<string> SexOptions { get; } = new() { "-", "Buck", "Doe" };

    public ObservableCollection<string> DeathReasonPickerOptions
    {
        get => this.deathReasonPickerOptions;
        private set => this.SetProperty(ref this.deathReasonPickerOptions, value);
    }

    public List<DeathReason> DeathReasonOptions
    {
        get => this.deathReasonOptions;
        set
        {
            if (this.SetProperty(ref this.deathReasonOptions, value))
            {
                this.RebuildDeathReasonPickerOptions();
            }
        }
    }

    public ObservableCollection<RatLitterSummary> LitterSummaries
    {
        get => this.litterSummaries;
        private set
        {
            if (this.SetProperty(ref this.litterSummaries, value))
            {
                this.OnPropertyChanged(nameof(this.ShowNoLitters));
            }
        }
    }

    public bool CanCreateLitter =>
        !string.IsNullOrEmpty(this.RatForm.Name) &&
        !string.IsNullOrEmpty(this.RatForm.Sex);

    public bool DisableCreateLitter => !this.CanCreateLitter;

    public bool ShowNoLitters => this.LitterSummaries.Count == 0;

    public bool ShowRatContent => this.HasCompletedLoad && !this.IsLoading && this.RatLoaded;
    public bool ShowRatNotFound => this.HasCompletedLoad && !this.IsLoading && !this.RatLoaded;

    protected override void OnPageLoadStateChanged()
    {
        this.OnPropertyChanged(nameof(this.ShowRatContent));
        this.OnPropertyChanged(nameof(this.ShowRatNotFound));
    }

    public bool ShowDeathSection => this.RatForm.Dead;

    public bool HasPhoto => this.Photo != null;
    public bool ShowMissingPhoto => this.PhotoMissing;
    public string PhotoButtonText => this.Photo != null || this.PhotoMissing ? "Replace photo" : "Add photo";
    public bool ShowRemovePhoto => this.Photo != null || this.PhotoMissing;

    public bool ShowOwnedRow => this.RatLoaded && this.Rat?.OwnerId == null;
    public bool ShowOwnerSection => this.RatLoaded && (!this.RatForm.Owned || this.Rat?.OwnerId != null);
    public string OwnerText => this.Rat?.OwnerId != null
        ? this.Rat.OwnerName ?? "Unnamed Owner"
        : "No owner";
    public bool ShowRemoveOwner => this.Rat?.OwnerId != null;
    public bool CanOpenOwner => this.Rat?.OwnerId != null;

    public int SelectedSexIndex
    {
        get => SexIndexFor(this.RatForm.Sex);
        set
        {
            if (value < 0 || value >= this.SexOptions.Count)
            {
                return;
            }

            var sex = value == 0 ? "-" : this.SexOptions[value];
            if (this.RatForm.Sex != sex)
            {
                this.RatForm.Sex = sex;
            }
        }
    }

    public string? SelectedSex => this.RatForm.Sex;

    public int SelectedDeathReasonIndex
    {
        get
        {
            if (this.RatForm.DeathReasonId == null)
            {
                return 0;
            }

            var index = this.DeathReasonOptions.FindIndex(r => r.Id == this.RatForm.DeathReasonId);
            return index < 0 ? 0 : index + 1;
        }
        set
        {
            if (value < 0 || value >= this.DeathReasonPickerOptions.Count)
            {
                return;
            }

            long? id = value <= 0
                ? null
                : value - 1 < this.DeathReasonOptions.Count
                    ? this.DeathReasonOptions[value - 1].Id
                    : null;
            if (this.RatForm.DeathReasonId != id)
            {
                this.RatForm.DeathReasonId = id;
            }
        }
    }

    public long? SelectedDeathReasonId => this.RatForm.DeathReasonId;

    private static int SexIndexFor(string? sex) => sex switch
    {
        "Buck" => 1,
        "Doe" => 2,
        _ => 0
    };

    public async Task InitializeAsync()
    {
        var rat = await this.Repository.GetRat(this.Id);
        if (rat == null)
        {
            this.RatLoaded = false;
            this.Rat = null!;
            this.RatForm = new RatForm();
            this.Photo = null;
            this.PhotoMissing = false;
            this.DeathReasonOptions = new List<DeathReason>();
            this.LitterSummaries = new ObservableCollection<RatLitterSummary>();
            this.UpdateOwnerPresentation();
            this.NotifyFormDerivedProperties();
            return;
        }

        RatPhoto? photo = null;
        var photoMissing = false;
        if (rat.PhotoId != null)
        {
            photo = await this.MediaRepository.GetPhoto(rat.PhotoId);
            photoMissing = photo == null;
        }

        var deathReasons = await this.OptionsRepository.GetDeathReasons(
            includeReasonId: rat.DeathReason?.Id);

        this.Rat = rat;
        this.Photo = photo;
        this.PhotoMissing = photoMissing;
        this.DeathReasonOptions = deathReasons;
        this.RatForm = new RatForm
        {
            Name = rat.Name,
            DateOfBirth = rat.DateOfBirth,
            Sex = rat.Sex?.ToString(),
            Variety = rat.Variety,
            Notes = rat.Notes,
            Dead = rat.Dead,
            DateOfDeath = rat.DateOfDeath,
            DeathReasonId = rat.DeathReason?.Id,
            Owned = rat.Owned
        };
        this.LitterSummaries = new ObservableCollection<RatLitterSummary>(
            rat.Litters.Select(litter => new RatLitterSummary(litter)));
        this.UpdateOwnerPresentation();
        this.NotifyFormDerivedProperties();
        this.RatLoaded = true;
    }

    /// <summary>
    /// Refreshes persisted related data (owner, photo, death reasons, litters) after returning from
    /// child navigation while keeping the user's in-progress form edits.
    /// </summary>
    public async Task RefreshPreservingDraftAsync()
    {
        var draft = this.RatLoaded ? EditRatDraft.Capture(this.RatForm) : null;
        await this.InitializeAsync();
        if (draft == null || !this.RatLoaded)
        {
            return;
        }

        draft.ApplyTo(this.RatForm);
        this.UpdateOwnerPresentation();
        this.NotifyFormDerivedProperties();
    }

    private void OnRatFormPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(RatForm.Name):
            case nameof(RatForm.Sex):
                this.OnPropertyChanged(nameof(this.CanCreateLitter));
                this.OnPropertyChanged(nameof(this.DisableCreateLitter));
                if (e.PropertyName == nameof(RatForm.Sex))
                {
                    this.OnPropertyChanged(nameof(this.SelectedSexIndex));
                    this.OnPropertyChanged(nameof(this.SelectedSex));
                }
                break;
            case nameof(RatForm.Owned):
                this.UpdateOwnerPresentation();
                break;
            case nameof(RatForm.Dead):
                this.OnPropertyChanged(nameof(this.ShowDeathSection));
                break;
            case nameof(RatForm.DeathReasonId):
                this.OnPropertyChanged(nameof(this.SelectedDeathReasonIndex));
                this.OnPropertyChanged(nameof(this.SelectedDeathReasonId));
                break;
        }
    }

    private void NotifyFormDerivedProperties()
    {
        this.OnPropertyChanged(nameof(this.CanCreateLitter));
        this.OnPropertyChanged(nameof(this.DisableCreateLitter));
        this.OnPropertyChanged(nameof(this.ShowDeathSection));
        this.OnPropertyChanged(nameof(this.SelectedSexIndex));
        this.OnPropertyChanged(nameof(this.SelectedSex));
        this.OnPropertyChanged(nameof(this.SelectedDeathReasonIndex));
        this.OnPropertyChanged(nameof(this.SelectedDeathReasonId));
    }

    private void UpdateOwnerPresentation()
    {
        this.OnPropertyChanged(nameof(this.ShowOwnedRow));
        this.OnPropertyChanged(nameof(this.ShowOwnerSection));
        this.OnPropertyChanged(nameof(this.OwnerText));
        this.OnPropertyChanged(nameof(this.ShowRemoveOwner));
        this.OnPropertyChanged(nameof(this.CanOpenOwner));
    }

    private void NotifyPhotoPresentationChanged()
    {
        this.OnPropertyChanged(nameof(this.HasPhoto));
        this.OnPropertyChanged(nameof(this.ShowMissingPhoto));
        this.OnPropertyChanged(nameof(this.PhotoButtonText));
        this.OnPropertyChanged(nameof(this.ShowRemovePhoto));
    }

    private void RebuildDeathReasonPickerOptions()
    {
        var options = new ObservableCollection<string> { "-" };
        foreach (var reason in this.DeathReasonOptions)
        {
            options.Add(reason.Reason);
        }

        this.DeathReasonPickerOptions = options;
        this.OnPropertyChanged(nameof(this.SelectedDeathReasonIndex));
        this.OnPropertyChanged(nameof(this.SelectedDeathReasonId));
    }

    public async Task NewLitter()
    {
        if (!this.CanCreateLitter)
        {
            return;
        }

        await this.SaveRat();
        var litter = await Litter.Create(this.LittersRepository);
        switch (this.Rat.Sex)
        {
            case Sex.Buck:
                await litter.SetSire(this.LittersRepository, this.Rat);
                break;
            case Sex.Doe:
                await litter.SetDam(this.LittersRepository, this.Rat);
                break;
        }

        await this.Nav.NavigateToAsync($"/litters/{litter.Id.Value}/edit");
    }

    public Task EditLitter(long litterId) => this.Nav.NavigateToAsync($"/litters/{litterId}/edit");

    public async Task SaveAndGoBack()
    {
        await this.SaveRat();
        await this.Nav.BackAsync();
    }

    public ConfirmationPrompt DeleteRatPrompt
    {
        get
        {
            var name = string.IsNullOrWhiteSpace(this.RatForm.Name)
                ? "this rat"
                : $"\"{this.RatForm.Name}\"";
            return new ConfirmationPrompt(
                "Delete rat?",
                $"This will permanently delete {name}, including their owner updates. They will also be removed " +
                "as a parent from any litters. The litters and their offspring will be kept. This cannot be undone.",
                "Delete rat");
        }
    }

    public void RequestDeleteRat() => this.RequestConfirmation(this.DeleteRatPrompt, this.DeleteRat);

    public async Task DeleteRat()
    {
        var photoId = this.Rat.PhotoId;
        await this.Repository.DeleteRat(this.Id);
        if (photoId != null)
        {
            await this.MediaRepository.DeletePhoto(photoId);
        }

        await this.Nav.NavigateToAsync("/rats");
    }

    public async Task AddOwner()
    {
        await this.SaveRat();
        var owner = await Owner.Create(this.OwnersRepository);
        if (await this.Rat.SetOwner(this.Repository, owner) == OwnerAddResult.Success)
        {
            this.UpdateOwnerPresentation();
            await this.Nav.NavigateToAsync($"/owners/{owner.Id.Value}/edit");
        }
    }

    public void OpenOwnerSearch()
    {
        this.OwnerSearchResults = new ObservableCollection<OwnerSearchResult>();
        this.OwnerSearchTerm = string.Empty;
        this.ShowOwnerSearch = true;
    }

    public async Task SearchOwner()
    {
        var results = await this.OwnersRepository.SearchOwner(this.OwnerSearchTerm);
        this.OwnerSearchResults = new ObservableCollection<OwnerSearchResult>(results);
    }

    public async Task SetResult(OwnerSearchResult result)
    {
        await this.SetOwnerResult(result);
        this.ShowOwnerSearch = false;
    }

    public Task OpenOwnerEdit() => this.Rat?.OwnerId is { } ownerId
        ? this.Nav.NavigateToAsync($"/owners/{ownerId.Value}/edit")
        : Task.CompletedTask;

    public async Task SetOwnerResult(OwnerSearchResult result)
    {
        this.Rat.Owned = this.RatForm.Owned;
        await this.Rat.SetOwner(this.Repository, result);
        this.UpdateOwnerPresentation();
    }

    public ConfirmationPrompt RemoveOwnerPrompt
    {
        get
        {
            var owner = string.IsNullOrWhiteSpace(this.Rat.OwnerName)
                ? "this owner"
                : $"\"{this.Rat.OwnerName}\"";
            return new ConfirmationPrompt(
                "Remove owner?",
                $"This will remove {owner} from this rat. The owner's record will be kept.",
                "Remove owner");
        }
    }

    public void RequestRemoveOwner() => this.RequestConfirmation(this.RemoveOwnerPrompt, this.RemoveOwner);

    public async Task RemoveOwner()
    {
        await this.Rat.RemoveOwner(this.Repository);
        this.UpdateOwnerPresentation();
    }

    public ConfirmationPrompt DeletePhotoPrompt => new(
        "Remove photo?",
        "This will permanently remove this rat's photo. This cannot be undone.",
        "Remove photo");

    public void RequestDeletePhoto() => this.RequestConfirmation(this.DeletePhotoPrompt, this.DeletePhoto);

    public string? PhotoErrorMessage
    {
        get => this.photoErrorMessage;
        private set
        {
            if (this.SetProperty(ref this.photoErrorMessage, value))
            {
                this.OnPropertyChanged(nameof(HasPhotoError));
            }
        }
    }

    public bool HasPhotoError => !string.IsNullOrEmpty(this.PhotoErrorMessage);

    public async Task UploadPhoto()
    {
        this.PhotoErrorMessage = null;
        try
        {
            using var result = await this.PhotoPicker.PickPhotoAsync();
            if (result == null)
            {
                return;
            }

            var profile = await this.ProfileRepository.GetDefaultProfile();
            var photoId = MediaIds.RatProfilePhoto(this.Rat.Id);

            if (this.Rat.PhotoId != photoId)
            {
                this.Rat.PhotoId = photoId;
                await this.Rat.Save(this.Repository);
            }

            await this.MediaRepository.SavePhoto(
                photoId,
                result.Stream,
                result.FileName,
                profile.Photo.MaxResolution,
                profile.Photo.CompressionEnabled);

            this.Photo = await this.MediaRepository.GetPhoto(photoId);
            this.PhotoMissing = this.Photo == null;
        }
        catch (Exception e)
        {
            this.ErrorContext.LastError = e.ToString();
            this.PhotoErrorMessage = "Could not save the photo.";
        }
    }

    public async Task DeletePhoto()
    {
        this.PhotoErrorMessage = null;
        try
        {
            var oldPhotoId = this.Rat.PhotoId;
            if (oldPhotoId == null)
            {
                return;
            }

            await this.MediaRepository.DeletePhoto(oldPhotoId);

            this.Rat.PhotoId = null;
            await this.Rat.Save(this.Repository);

            this.Photo = null;
            this.PhotoMissing = false;
        }
        catch (Exception e)
        {
            this.ErrorContext.LastError = e.ToString();
            this.PhotoErrorMessage = "Could not remove the photo.";
        }
    }

    private async Task SaveRat()
    {
        Enum.TryParse<Sex>(this.RatForm.Sex, out var sex);

        this.Rat.Name = this.RatForm.Name;
        this.Rat.Sex = sex != Sex.Error ? sex : null;
        this.Rat.Variety = this.RatForm.Variety;
        this.Rat.DateOfBirth = this.RatForm.DateOfBirth;
        this.Rat.Notes = this.RatForm.Notes;
        this.Rat.DateOfDeath = this.RatForm.DateOfDeath;
        this.Rat.Owned = this.RatForm.Owned;
        this.Rat.Dead = this.RatForm.Dead;
        var deathReason = this.DeathReasonOptions.FirstOrDefault(x => x.Id == this.RatForm.DeathReasonId);
        this.Rat.DeathReason = deathReason == null
            ? null
            : new RatDeathReason(deathReason.Id, deathReason.Reason);

        await this.Rat.Save(this.Repository);
    }

    private sealed record EditRatDraft(
        string? Name,
        DateOnly? DateOfBirth,
        bool Dead,
        DateOnly? DateOfDeath,
        long? DeathReasonId,
        string? Sex,
        string? Variety,
        string? Notes,
        bool Owned)
    {
        public static EditRatDraft Capture(RatForm form) => new(
            form.Name,
            form.DateOfBirth,
            form.Dead,
            form.DateOfDeath,
            form.DeathReasonId,
            form.Sex,
            form.Variety,
            form.Notes,
            form.Owned);

        public void ApplyTo(RatForm form)
        {
            form.Name = this.Name;
            form.DateOfBirth = this.DateOfBirth;
            form.Dead = this.Dead;
            form.DateOfDeath = this.DateOfDeath;
            form.DeathReasonId = this.DeathReasonId;
            form.Sex = this.Sex;
            form.Variety = this.Variety;
            form.Notes = this.Notes;
            form.Owned = this.Owned;
        }
    }
}

public class RatForm : ObservableViewModel
{
    private string? name;
    private DateOnly? dateOfBirth;
    private bool dead;
    private DateOnly? dateOfDeath;
    private long? deathReasonId;
    private string? sex;
    private string? variety;
    private string? notes;
    private bool owned = true;

    public string? Name
    {
        get => this.name;
        set => this.SetProperty(ref this.name, value);
    }

    public DateOnly? DateOfBirth
    {
        get => this.dateOfBirth;
        set => this.SetProperty(ref this.dateOfBirth, value);
    }

    public bool Dead
    {
        get => this.dead;
        set => this.SetProperty(ref this.dead, value);
    }

    public DateOnly? DateOfDeath
    {
        get => this.dateOfDeath;
        set => this.SetProperty(ref this.dateOfDeath, value);
    }

    public long? DeathReasonId
    {
        get => this.deathReasonId;
        set => this.SetProperty(ref this.deathReasonId, value);
    }

    public string? Sex
    {
        get => this.sex;
        set => this.SetProperty(ref this.sex, value);
    }

    public string? Variety
    {
        get => this.variety;
        set => this.SetProperty(ref this.variety, value);
    }

    public string? Notes
    {
        get => this.notes;
        set => this.SetProperty(ref this.notes, value);
    }

    public bool Owned
    {
        get => this.owned;
        set => this.SetProperty(ref this.owned, value);
    }
}
