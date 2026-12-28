using Basemix.Lib.OwnerUpdates.Persistence;
using Basemix.OwnerUpdates;
using Microsoft.AspNetCore.Components;

namespace Basemix.Pages;

public partial class OwnerUpdates
{
    [Inject] public IOwnerUpdatesRepository UpdatesRepository { get; set; } = null!;

    [Parameter] public long RatId { get; set; }

    public OwnerUpdatesViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new OwnerUpdatesViewModel
        {
            RatId = this.RatId,
            UpdatesRepository = this.UpdatesRepository
        };
        await this.Vm.InitializeAsync();
    }
}
