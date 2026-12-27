using Basemix.Components;
using Basemix.Lib.Owners;
using Basemix.Lib.Owners.Persistence;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class EditOwner
{
    [Inject] public IOwnersRepository Repository { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    
    [Parameter] public long Id { get; set; }
    
    public bool OwnerLoaded { get; private set; }
    public Owner Owner { get; private set; } = null!;

    public ConfirmationPrompt? PendingConfirmation { get; private set; }
    private Func<Task>? pendingConfirmationAction;

    protected override async Task OnParametersSetAsync()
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
        await this.JsRuntime.GoBackAsync();
    }

    public void RequestDelete()
    {
        var name = string.IsNullOrWhiteSpace(this.Owner.Name)
            ? "this owner"
            : $"\"{this.Owner.Name}\"";
        this.PendingConfirmation = new(
            "Delete owner?",
            $"This will permanently delete {name}. Any rats owned by them will be kept but will no " +
            "longer have an owner. This cannot be undone.",
            "Delete owner");
        this.pendingConfirmationAction = this.Delete;
    }

    public async Task Delete()
    {
        await this.Repository.DeleteOwner(this.Owner.Id);
        this.Nav.NavigateTo("/owners");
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
}