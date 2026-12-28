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
        await this.viewModel.InitializeAsync();

        var stats = this.viewModel.Stats;
        var bred = stats.BredLitters;
        this.BredSection.IsVisible = bred.TotalBredRats > 0;
        this.BredSummary.Text =
            $"Total bred: {bred.TotalBredRats} rats ({bred.TotalBucks} bucks & {bred.TotalDoes} does)\n" +
            $"Total not recorded dead: {bred.TotalNotRecordedDead} rats\n" +
            $"Average gestation period: {bred.AverageGestationDays.TotalDays} days\n" +
            $"Total rehomed: {bred.TotalRehomed} rats";
        this.BredLifespan.Text =
            (bred.LongestLife.TotalDays > 0
                ? $"Longest life of a bred rat: {this.viewModel.Yearify(bred.LongestLife)} years ({bred.LongestLife.TotalDays} days)\n"
                : string.Empty) +
            (bred.AverageAge.TotalDays > 0
                ? $"Average age of bred rats: {this.viewModel.Yearify(bred.AverageAge)} years ({bred.AverageAge.TotalDays} days)"
                : string.Empty);
        this.BredLifespan.IsVisible = !string.IsNullOrEmpty(this.BredLifespan.Text);
        this.BredLitterStats.Text =
            $"Smallest litter: {bred.SmallestLitter} rats\n" +
            $"Biggest litter: {bred.BiggestLitter} rats\n" +
            $"Average litter size: {Math.Round(bred.AverageLitterSize, 2)} rats";
        this.BredStillborn.Text = $"Total stillborn: {bred.TotalStillborn}";
        this.BredStillborn.IsVisible = bred.TotalStillborn > 0;

        var owned = stats.OwnedRats;
        this.OwnedSection.IsVisible = owned.Total > 0;
        this.OwnedSummary.Text =
            $"Total: {owned.Total} rats ({owned.TotalBucks} bucks & {owned.TotalDoes} does)\n" +
            $"Total not recorded dead: {owned.TotalNotRecordedDead} rats";
        this.OwnedLifespan.Text =
            (owned.LongestLife.TotalDays > 0
                ? $"Longest life: {this.viewModel.Yearify(owned.LongestLife)} years ({owned.LongestLife.TotalDays} days)\n"
                : string.Empty) +
            (owned.AverageAge.TotalDays > 0
                ? $"Average age: {this.viewModel.Yearify(owned.AverageAge)} years ({owned.AverageAge.TotalDays} days)"
                : string.Empty);
        this.OwnedLifespan.IsVisible = !string.IsNullOrEmpty(this.OwnedLifespan.Text);
        this.OwnedVariety.Text =
            $"Most common variety: {owned.MostCommonVariety} ({owned.MostCommonVarietyCount} rats)";

        var owners = stats.Owners.TopOwners;
        this.OwnersSection.IsVisible = owners.Count > 0;
        this.TopOwners.Text = string.Join('\n', owners.Select((owner, index) => $"{index + 1}. {owner.Name} ({owner.RatCount} rats)"));

        var system = stats.System;
        this.SystemStats.Text =
            $"Total rats in database: {system.TotalRats} ({system.TotalOwnedRats} owned)\n" +
            $"Total litters in database: {system.TotalLitters} ({system.TotalBredLitters} bred)\n" +
            $"Total owners in database: {system.TotalOwners}\n" +
            $"Database created on: {system.DatabaseCreatedOn.ToLocalizedString()}";
    }
}
