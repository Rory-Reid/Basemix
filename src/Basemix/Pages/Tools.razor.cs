using Basemix.Db;
using Basemix.Lib;
using Basemix.Shared;
using Basemix.Tools;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class Tools : IDisposable
{
    [Inject] public GetDataDirectory GetDataDirectory { get; set; } = null!;
    [Inject] public GetDatabasePath GetDatabasePath { get; set; } = null!;
    [Inject] public Migrator Migrator { get; set; } = null!;
    [Inject] public MediaMigrator MediaMigrator { get; set; } = null!;
    [Inject] public ErrorContext ErrorContext { get; set; } = null!;
    [Inject] public IFileService FileService { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    public ToolsViewModel Vm { get; private set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        this.Vm = new ToolsViewModel
        {
            GetDataDirectory = this.GetDataDirectory,
            GetDatabasePath = this.GetDatabasePath,
            Migrator = this.Migrator,
            MediaMigrator = this.MediaMigrator,
            ErrorContext = this.ErrorContext,
            FileService = this.FileService,
            Nav = new BlazorNavigator(this.Nav, this.JsRuntime)
        };
        await this.Vm.InitializeAsync();
    }

    public void Dispose()
    {
        this.Vm?.Dispose();
    }
}
