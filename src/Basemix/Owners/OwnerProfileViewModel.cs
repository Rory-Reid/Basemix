using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;

namespace Basemix.Owners;

public class OwnerProfileViewModel : ObservableViewModel, IInitializableViewModel
{
    public IOwnersRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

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

    public bool ShowOwnerContent => this.OwnerLoaded;
    public bool ShowOwnerNotFound => !this.OwnerLoaded;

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

        this.OwnerLoaded = true;
        this.Owner = owner;
        this.Display = OwnerProfileDisplay.Create(owner);
    }

    public void Edit()
    {
        this.Nav.NavigateTo($"/owners/{this.Id}/edit");
    }

    public void OpenRatProfile(long ratId)
    {
        this.Nav.NavigateTo($"/rats/{ratId}");
    }
}
