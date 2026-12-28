using Basemix.Lib.Statistics;
using Basemix.Lib.Statistics.Persistence;
using Basemix.Shared;

namespace Basemix.Statistics;

public class StatisticsViewModel : ObservableViewModel, IInitializableViewModel
{
    public IStatisticsRepository StatisticsRepository { get; set; } = null!;

    private StatisticsOverview stats = new();
    private StatisticsDisplay display = StatisticsDisplay.Empty;

    public StatisticsOverview Stats
    {
        get => this.stats;
        set => this.SetProperty(ref this.stats, value);
    }

    public StatisticsDisplay Display
    {
        get => this.display;
        private set => this.SetProperty(ref this.display, value);
    }

    public async Task InitializeAsync()
    {
        this.Stats = await this.StatisticsRepository.GetStatisticsOverview();
        this.Display = StatisticsDisplay.Create(this.Stats);
    }

    public double Yearify(TimeSpan timeSpan) => StatisticsDisplay.Yearify(timeSpan);
}
