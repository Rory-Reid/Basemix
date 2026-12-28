using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Basemix.Shared;

namespace Basemix.Owners;

public class EditOwnerViewModel : ConfirmingViewModel, IInitializableViewModel
{
    public IOwnersRepository Repository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

    public long Id { get; set; }

    public bool OwnerLoaded { get; private set; }
    public Owner Owner { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var owner = await this.Repository.GetOwner(this.Id);
        if (owner == null)
        {
            return;
        }

        this.OwnerLoaded = true;
        this.Owner = owner;
    }

    public async Task SaveAndGoBack()
    {
        await this.Owner.Save(this.Repository);
        this.Nav.Back();
    }

    public void RequestDelete()
    {
        var name = string.IsNullOrWhiteSpace(this.Owner.Name)
            ? "this owner"
            : $"\"{this.Owner.Name}\"";
        this.RequestConfirmation(
            new ConfirmationPrompt(
                "Delete owner?",
                $"This will permanently delete {name}. Any rats owned by them will be kept but will no " +
                "longer have an owner. This cannot be undone.",
                "Delete owner"),
            this.Delete);
    }

    public async Task Delete()
    {
        await this.Repository.DeleteOwner(this.Owner.Id);
        this.Nav.NavigateTo("/owners");
    }
}
