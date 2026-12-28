using Basemix.Lib;
using Basemix.Services;

namespace Basemix.Statistics.Native;

public partial class StatisticsPage : ContentPage
{
    private StatisticsViewModel? viewModel;

    public StatisticsPage()
    {
        this.InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        this.viewModel = ServiceHelper.GetRequiredService<StatisticsViewModel>();
        await Task.Run(() => this.viewModel.InitializeAsync());

        var stats = this.viewModel.Stats;
        var bred = stats.BredLitters;
        this.BredSection.IsVisible = bred.TotalBredRats > 0;
        this.BredSummary.Text =
            $"{bred.TotalBredRats} rats ({bred.TotalBucks} bucks & {bred.TotalDoes} does)";
        this.BredNotRecordedDead.Text = $"{bred.TotalNotRecordedDead} rats";
        this.BredAverageGestation.Text = $"{bred.AverageGestationDays.TotalDays} days";
        this.BredRehomed.Text = $"{bred.TotalRehomed} rats";

        this.BredLongestLifeRow.IsVisible = bred.LongestLife.TotalDays > 0;
        if (bred.LongestLife.TotalDays > 0)
        {
            this.BredLongestLife.Text =
                $"{this.viewModel.Yearify(bred.LongestLife)} years ({bred.LongestLife.TotalDays} days)";
        }

        this.BredAverageAgeRow.IsVisible = bred.AverageAge.TotalDays > 0;
        if (bred.AverageAge.TotalDays > 0)
        {
            this.BredAverageAge.Text =
                $"{this.viewModel.Yearify(bred.AverageAge)} years ({bred.AverageAge.TotalDays} days)";
        }

        this.BredLifespanSection.IsVisible = bred.LongestLife.TotalDays > 0 || bred.AverageAge.TotalDays > 0;
        this.BredSmallestLitter.Text = $"{bred.SmallestLitter} rats";
        this.BredBiggestLitter.Text = $"{bred.BiggestLitter} rats";
        this.BredAverageLitterSize.Text = $"{Math.Round(bred.AverageLitterSize, 2)} rats";
        this.BredStillbornRow.IsVisible = bred.TotalStillborn > 0;
        this.BredStillborn.Text = $"{bred.TotalStillborn}";

        var owned = stats.OwnedRats;
        this.OwnedSection.IsVisible = owned.Total > 0;
        this.OwnedSummary.Text =
            $"{owned.Total} rats ({owned.TotalBucks} bucks & {owned.TotalDoes} does)";
        this.OwnedNotRecordedDead.Text = $"{owned.TotalNotRecordedDead} rats";

        this.OwnedLongestLifeRow.IsVisible = owned.LongestLife.TotalDays > 0;
        if (owned.LongestLife.TotalDays > 0)
        {
            this.OwnedLongestLife.Text =
                $"{this.viewModel.Yearify(owned.LongestLife)} years ({owned.LongestLife.TotalDays} days)";
        }

        this.OwnedAverageAgeRow.IsVisible = owned.AverageAge.TotalDays > 0;
        if (owned.AverageAge.TotalDays > 0)
        {
            this.OwnedAverageAge.Text =
                $"{this.viewModel.Yearify(owned.AverageAge)} years ({owned.AverageAge.TotalDays} days)";
        }

        this.OwnedLifespanSection.IsVisible = owned.LongestLife.TotalDays > 0 || owned.AverageAge.TotalDays > 0;
        this.OwnedVariety.Text =
            $"{owned.MostCommonVariety} ({owned.MostCommonVarietyCount} rats)";

        var owners = stats.Owners.TopOwners;
        this.OwnersSection.IsVisible = owners.Count > 0;
        this.TopOwners.Text = string.Join('\n', owners.Select((owner, index) => $"{index + 1}. {owner.Name} ({owner.RatCount} rats)"));

        var system = stats.System;
        this.SystemTotalRats.Text = $"{system.TotalRats} ({system.TotalOwnedRats} owned)";
        this.SystemTotalLitters.Text = $"{system.TotalLitters} ({system.TotalBredLitters} bred)";
        this.SystemTotalOwners.Text = $"{system.TotalOwners}";
        this.SystemCreatedOn.Text = system.DatabaseCreatedOn.ToLocalizedString();
    }
}
