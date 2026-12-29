using Basemix.Lib;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Litters;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class LitterProfile
{
    [Inject] public ILittersRepository Repository { get; set; } = null!;
    [Inject] public IRatsRepository RatsRepository { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;
    [Inject] public NowDateOnly Now { get; set; } = null!;
    [Inject] public LitterEstimator Estimator { get; set; } = null!;

    [Parameter] public long Id { get; set; }

    public LitterProfileViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new LitterProfileViewModel(
            this.Repository,
            this.RatsRepository,
            new BlazorNavigator(this.Nav, this.JsRuntime),
            this.Now,
            this.Estimator)
        {
            Id = this.Id
        };
        await this.Vm.InitializeAsync();
    }
}
