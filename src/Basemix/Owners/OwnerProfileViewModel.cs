using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;

namespace Basemix.Owners;

public class OwnerProfileViewModel : PageViewModel, IInitializableViewModel
{
    private IOwnersRepository Repository { get; }
    private INavigator Nav { get; }

    public OwnerProfileViewModel(IOwnersRepository repository, INavigator nav)
    {
        this.Repository = repository;
        this.Nav = nav;
    }

    public long Id { get; set; }

    private bool ownerLoaded;
    private Owner owner = null!;
    private OwnerProfileDisplay display = OwnerProfileDisplay.Empty;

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

    public OwnerProfileDisplay Display
    {
        get => this.display;
        private set => this.SetProperty(ref this.display, value);
    }

    public async Task InitializeAsync()
    {
        var owner = await this.Repository.GetOwner(this.Id);
        if (owner == null)
        {
            this.OwnerLoaded = false;
            this.Owner = null!;
            this.Display = OwnerProfileDisplay.Empty;
            return;
        }

        this.Owner = owner;
        this.Display = OwnerProfileDisplay.Create(owner);
        this.OwnerLoaded = true;
    }

    public Task Edit() => this.Nav.NavigateToAsync($"/owners/{this.Id}/edit");

    public Task OpenRatProfile(long ratId) => this.Nav.NavigateToAsync($"/rats/{ratId}");
}
