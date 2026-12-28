using Basemix.Import;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;

namespace Basemix.Pages;

public partial class ImportRatRecords
{
    [Inject] public ILittersRepository LittersRepository { get; set; } = null!;
    [Inject] public IRatsRepository RatsRepository { get; set; } = null!;
    [Inject] public IOwnersRepository OwnersRepository { get; set; } = null!;
    [Inject] public IFileService FileService { get; set; } = null!;

    public ImportRatRecordsViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new ImportRatRecordsViewModel
        {
            LittersRepository = this.LittersRepository,
            RatsRepository = this.RatsRepository,
            OwnersRepository = this.OwnersRepository,
            FileService = this.FileService
        };
        await this.Vm.InitializeAsync();
    }
}
