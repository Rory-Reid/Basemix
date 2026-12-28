using Basemix.Lib.Statistics;
using Basemix.Lib.Statistics.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Statistics;

public class StatisticsViewModel : ObservableObject, IInitializableViewModel
{
    public IStatisticsRepository StatisticsRepository { get; set; } = null!;

    public StatisticsOverview Stats { get; set; } = new();

    public async Task InitializeAsync()
    {
        this.Stats = await this.StatisticsRepository.GetStatisticsOverview();
    }

    public double Yearify(TimeSpan timeSpan) =>
        Math.Round(timeSpan.TotalDays / 365, 2);
}
