using Basemix.Lib.Statistics.Persistence;
using Basemix.Statistics;
using Microsoft.AspNetCore.Components;

namespace Basemix.Pages;

public partial class Statistics
{
    [Inject] public IStatisticsRepository StatisticsRepository { get; set; } = null!;

    public StatisticsViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new StatisticsViewModel
        {
            StatisticsRepository = this.StatisticsRepository
        };
        await this.Vm.InitializeAsync();
    }
}
