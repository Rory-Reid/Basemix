using Basemix.Lib.Owners.Persistence;
using Basemix.Owners;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class EditOwner
{
    [Inject] public IOwnersRepository Repository { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    [Parameter] public long Id { get; set; }

    public EditOwnerViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new EditOwnerViewModel
        {
            Id = this.Id,
            Repository = this.Repository,
            Nav = new BlazorNavigator(this.Nav, this.JsRuntime)
        };
        await this.Vm.InitializeAsync();
    }
}
