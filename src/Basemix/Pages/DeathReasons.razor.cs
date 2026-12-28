using Basemix.Lib.Settings.Persistence;
using Basemix.Settings;
using Microsoft.AspNetCore.Components;

namespace Basemix.Pages;

public partial class DeathReasons
{
    [Inject] public IOptionsRepository Repository { get; set; } = null!;

    public DeathReasonsViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new DeathReasonsViewModel
        {
            Repository = this.Repository
        };
        await this.Vm.InitializeAsync();
    }
}
