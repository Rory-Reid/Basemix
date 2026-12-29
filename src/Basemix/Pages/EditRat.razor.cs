using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Media.Persistence;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Rats;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class EditRat
{
    [Inject] public IRatsRepository Repository { get; set; } = null!;
    [Inject] public ILittersRepository LittersRepository { get; set; } = null!;
    [Inject] public IOwnersRepository OwnersRepository { get; set; } = null!;
    [Inject] public IOptionsRepository OptionsRepository { get; set; } = null!;
    [Inject] public IProfileRepository ProfileRepository { get; set; } = null!;
    [Inject] public IMediaRepository MediaRepository { get; set; } = null!;
    [Inject] public IPhotoPicker PhotoPicker { get; set; } = null!;
    [Inject] public ErrorContext ErrorContext { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    [Parameter] public long Id { get; set; }

    public EditRatViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new EditRatViewModel(
            this.Repository,
            this.LittersRepository,
            this.OwnersRepository,
            this.OptionsRepository,
            this.ProfileRepository,
            this.MediaRepository,
            this.PhotoPicker,
            this.ErrorContext,
            new BlazorNavigator(this.Nav, this.JsRuntime))
        {
            Id = this.Id
        };
        await this.Vm.InitializeAsync();
    }
}
