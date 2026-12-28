using Basemix.Lib.Statistics;
using Basemix.Shared;
using Basemix.Statistics;
using Shouldly;

namespace Basemix.Tests.Statistics;

public class StatisticsDisplayTests
{
    private static StatisticsOverview EmptyOverview() => new()
    {
        BredLitters = new(),
        OwnedRats = new(),
        Owners = new() { TopOwners = Array.Empty<StatisticsOverview.OwnersOverview.Owner>() },
        System = new()
    };

    [Fact]
    public void Create_formats_all_sections_rows_and_visibility()
    {
        var createdOn = new DateTime(2024, 5, 6);
        var stats = new StatisticsOverview
        {
            BredLitters = new()
            {
                TotalBredRats = 10,
                TotalBucks = 4,
                TotalDoes = 6,
                TotalNotRecordedDead = 2,
                AverageGestationDays = TimeSpan.FromDays(22),
                TotalRehomed = 3,
                LongestLife = TimeSpan.FromDays(730),
                AverageAge = TimeSpan.FromDays(365),
                SmallestLitter = 2,
                BiggestLitter = 12,
                AverageLitterSize = 7.333,
                TotalStillborn = 1
            },
            OwnedRats = new()
            {
                Total = 5,
                TotalBucks = 2,
                TotalDoes = 3,
                TotalNotRecordedDead = 1,
                LongestLife = TimeSpan.FromDays(1095),
                AverageAge = TimeSpan.Zero,
                MostCommonVariety = "Blue",
                MostCommonVarietyCount = 2
            },
            Owners = new()
            {
                TopOwners = new[]
                {
                    new StatisticsOverview.OwnersOverview.Owner("Alice", 3),
                    new StatisticsOverview.OwnersOverview.Owner("Bob", 1)
                }
            },
            System = new()
            {
                TotalRats = 20,
                TotalOwnedRats = 8,
                TotalLitters = 4,
                TotalBredLitters = 2,
                TotalOwners = 6,
                DatabaseCreatedOn = createdOn
            }
        };

        var display = StatisticsDisplay.Create(stats);

        display.ShowBredSection.ShouldBeTrue();
        display.BredSummary.ShouldBe("10 rats (4 bucks & 6 does)");
        display.BredNotRecordedDead.ShouldBe("2 rats");
        display.BredAverageGestation.ShouldBe("22 days");
        display.BredRehomed.ShouldBe("3 rats");
        display.ShowBredLongestLife.ShouldBeTrue();
        display.BredLongestLife.ShouldBe("2 years (730 days)");
        display.ShowBredAverageAge.ShouldBeTrue();
        display.BredAverageAge.ShouldBe("1 years (365 days)");
        display.ShowBredLifespanSection.ShouldBeTrue();
        display.BredSmallestLitter.ShouldBe("2 rats");
        display.BredBiggestLitter.ShouldBe("12 rats");
        display.BredAverageLitterSize.ShouldBe("7.33 rats");
        display.ShowBredStillborn.ShouldBeTrue();
        display.BredStillborn.ShouldBe("1");

        display.ShowOwnedSection.ShouldBeTrue();
        display.OwnedSummary.ShouldBe("5 rats (2 bucks & 3 does)");
        display.OwnedNotRecordedDead.ShouldBe("1 rats");
        display.ShowOwnedLongestLife.ShouldBeTrue();
        display.OwnedLongestLife.ShouldBe("3 years (1095 days)");
        display.ShowOwnedAverageAge.ShouldBeFalse();
        display.OwnedAverageAge.ShouldBeEmpty();
        display.ShowOwnedLifespanSection.ShouldBeTrue();
        display.OwnedVariety.ShouldBe("Blue (2 rats)");

        display.ShowOwnersSection.ShouldBeTrue();
        display.TopOwnersText.ShouldBe("1. Alice (3 rats)\n2. Bob (1 rats)");

        display.SystemTotalRats.ShouldBe("20 (8 owned)");
        display.SystemTotalLitters.ShouldBe("4 (2 bred)");
        display.SystemTotalOwners.ShouldBe("6");
        display.SystemCreatedOn.ShouldBe(DateDisplay.FormatDate(DateOnly.FromDateTime(createdOn)));
    }

    [Fact]
    public void Empty_overview_hides_optional_sections_and_rows()
    {
        var display = StatisticsDisplay.Create(EmptyOverview());

        display.ShowBredSection.ShouldBeFalse();
        display.ShowBredLongestLife.ShouldBeFalse();
        display.ShowBredAverageAge.ShouldBeFalse();
        display.ShowBredLifespanSection.ShouldBeFalse();
        display.ShowBredStillborn.ShouldBeFalse();
        display.ShowOwnedSection.ShouldBeFalse();
        display.ShowOwnedLongestLife.ShouldBeFalse();
        display.ShowOwnedAverageAge.ShouldBeFalse();
        display.ShowOwnedLifespanSection.ShouldBeFalse();
        display.ShowOwnersSection.ShouldBeFalse();
        display.TopOwnersText.ShouldBeEmpty();
    }

    [Fact]
    public void Empty_display_is_safe_for_initial_binding()
    {
        StatisticsDisplay.Empty.ShowBredSection.ShouldBeFalse();
        StatisticsDisplay.Empty.ShowOwnedSection.ShouldBeFalse();
        StatisticsDisplay.Empty.ShowOwnersSection.ShouldBeFalse();
        StatisticsDisplay.Empty.BredSummary.ShouldBeEmpty();
        StatisticsDisplay.Empty.TopOwnersText.ShouldBeEmpty();
    }

    [Fact]
    public void Yearify_rounds_years_to_two_decimal_places()
    {
        StatisticsDisplay.Yearify(TimeSpan.FromDays(730)).ShouldBe(2);
        StatisticsDisplay.Yearify(TimeSpan.FromDays(500)).ShouldBe(Math.Round(500.0 / 365, 2));
    }
}
