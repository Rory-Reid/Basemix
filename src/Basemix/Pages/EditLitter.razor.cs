using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Litters;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class EditLitter
{
    [Inject] public ILittersRepository Repository { get; set; } = null!;
    [Inject] public IRatsRepository RatsRepository { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    [Parameter] public long Id { get; set; }

    public EditLitterViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new EditLitterViewModel
        {
            Id = this.Id,
            Repository = this.Repository,
            RatsRepository = this.RatsRepository,
            Nav = new BlazorNavigator(this.Nav, this.JsRuntime)
        };
        await this.Vm.InitializeAsync();
    }
}
