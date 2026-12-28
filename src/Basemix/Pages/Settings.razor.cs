using Basemix.Lib.Settings.Persistence;
using Basemix.Settings;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class Settings
{
    [Inject] public IProfileRepository Repository { get; set; } = null!;
    [Inject] public IUiModeStore UiModeStore { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    public SettingsViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new SettingsViewModel
        {
            Repository = this.Repository,
            UiModeStore = this.UiModeStore,
            Nav = new BlazorNavigator(this.Nav, this.JsRuntime)
        };
        await this.Vm.InitializeAsync();
    }
}
