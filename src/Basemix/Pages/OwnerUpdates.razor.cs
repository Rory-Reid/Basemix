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
        this.Vm = new OwnerUpdatesViewModel(this.UpdatesRepository)
        {
            RatId = this.RatId
        };
        await this.Vm.InitializeAsync();
    }
}
