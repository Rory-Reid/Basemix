using Basemix.Lib.Statistics;
using Basemix.Shared;

namespace Basemix.Statistics;

/// <summary>
/// Pure display model for the statistics page. Owns formatting and visibility rules so the native
/// page can bind directly without computing text or flags in code-behind.
/// </summary>
public sealed record StatisticsDisplay
{
    public static StatisticsDisplay Empty { get; } = new();

    public bool ShowBredSection { get; init; }
    public string BredSummary { get; init; } = string.Empty;
    public string BredNotRecordedDead { get; init; } = string.Empty;
    public string BredAverageGestation { get; init; } = string.Empty;
    public string BredRehomed { get; init; } = string.Empty;
    public bool ShowBredLongestLife { get; init; }
    public string BredLongestLife { get; init; } = string.Empty;
    public bool ShowBredAverageAge { get; init; }
    public string BredAverageAge { get; init; } = string.Empty;
    public bool ShowBredLifespanSection { get; init; }
    public string BredSmallestLitter { get; init; } = string.Empty;
    public string BredBiggestLitter { get; init; } = string.Empty;
    public string BredAverageLitterSize { get; init; } = string.Empty;
    public bool ShowBredStillborn { get; init; }
    public string BredStillborn { get; init; } = string.Empty;

    public bool ShowOwnedSection { get; init; }
    public string OwnedSummary { get; init; } = string.Empty;
    public string OwnedNotRecordedDead { get; init; } = string.Empty;
    public bool ShowOwnedLongestLife { get; init; }
    public string OwnedLongestLife { get; init; } = string.Empty;
    public bool ShowOwnedAverageAge { get; init; }
    public string OwnedAverageAge { get; init; } = string.Empty;
    public bool ShowOwnedLifespanSection { get; init; }
    public string OwnedVariety { get; init; } = string.Empty;

    public bool ShowOwnersSection { get; init; }
    public string TopOwnersText { get; init; } = string.Empty;

    public string SystemTotalRats { get; init; } = string.Empty;
    public string SystemTotalLitters { get; init; } = string.Empty;
    public string SystemTotalOwners { get; init; } = string.Empty;
    public string SystemCreatedOn { get; init; } = string.Empty;

    public static double Yearify(TimeSpan timeSpan) =>
        Math.Round(timeSpan.TotalDays / 365, 2);

    public static StatisticsDisplay Create(StatisticsOverview stats)
    {
        var bred = stats.BredLitters;
        var bredHasLongestLife = bred.LongestLife.TotalDays > 0;
        var bredHasAverageAge = bred.AverageAge.TotalDays > 0;

        var owned = stats.OwnedRats;
        var ownedHasLongestLife = owned.LongestLife.TotalDays > 0;
        var ownedHasAverageAge = owned.AverageAge.TotalDays > 0;

        var owners = stats.Owners.TopOwners;
        var system = stats.System;

        return new StatisticsDisplay
        {
            ShowBredSection = bred.TotalBredRats > 0,
            BredSummary = $"{bred.TotalBredRats} rats ({bred.TotalBucks} bucks & {bred.TotalDoes} does)",
            BredNotRecordedDead = $"{bred.TotalNotRecordedDead} rats",
            BredAverageGestation = $"{bred.AverageGestationDays.TotalDays} days",
            BredRehomed = $"{bred.TotalRehomed} rats",
            ShowBredLongestLife = bredHasLongestLife,
            BredLongestLife = bredHasLongestLife
                ? $"{Yearify(bred.LongestLife)} years ({bred.LongestLife.TotalDays} days)"
                : string.Empty,
            ShowBredAverageAge = bredHasAverageAge,
            BredAverageAge = bredHasAverageAge
                ? $"{Yearify(bred.AverageAge)} years ({bred.AverageAge.TotalDays} days)"
                : string.Empty,
            ShowBredLifespanSection = bredHasLongestLife || bredHasAverageAge,
            BredSmallestLitter = $"{bred.SmallestLitter} rats",
            BredBiggestLitter = $"{bred.BiggestLitter} rats",
            BredAverageLitterSize = $"{Math.Round(bred.AverageLitterSize, 2)} rats",
            ShowBredStillborn = bred.TotalStillborn > 0,
            BredStillborn = $"{bred.TotalStillborn}",

            ShowOwnedSection = owned.Total > 0,
            OwnedSummary = $"{owned.Total} rats ({owned.TotalBucks} bucks & {owned.TotalDoes} does)",
            OwnedNotRecordedDead = $"{owned.TotalNotRecordedDead} rats",
            ShowOwnedLongestLife = ownedHasLongestLife,
            OwnedLongestLife = ownedHasLongestLife
                ? $"{Yearify(owned.LongestLife)} years ({owned.LongestLife.TotalDays} days)"
                : string.Empty,
            ShowOwnedAverageAge = ownedHasAverageAge,
            OwnedAverageAge = ownedHasAverageAge
                ? $"{Yearify(owned.AverageAge)} years ({owned.AverageAge.TotalDays} days)"
                : string.Empty,
            ShowOwnedLifespanSection = ownedHasLongestLife || ownedHasAverageAge,
            OwnedVariety = $"{owned.MostCommonVariety} ({owned.MostCommonVarietyCount} rats)",

            ShowOwnersSection = owners.Count > 0,
            TopOwnersText = string.Join('\n', owners.Select((owner, index) =>
                $"{index + 1}. {owner.Name} ({owner.RatCount} rats)")),

            SystemTotalRats = $"{system.TotalRats} ({system.TotalOwnedRats} owned)",
            SystemTotalLitters = $"{system.TotalLitters} ({system.TotalBredLitters} bred)",
            SystemTotalOwners = $"{system.TotalOwners}",
            SystemCreatedOn = DateDisplay.FormatDate(DateOnly.FromDateTime(system.DatabaseCreatedOn))
        };
    }
}
