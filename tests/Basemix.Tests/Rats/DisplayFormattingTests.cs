using Basemix.Shared;
using Shouldly;

namespace Basemix.Tests.Rats;

public class DisplayFormattingTests
{
    [Fact]
    public void Date_display_uses_shared_day_month_year_format()
    {
        var date = new DateOnly(2020, 1, 2);

        DateDisplay.Format.ShouldBe("d MMM yyyy");
        DateDisplay.FormatDate(date).ShouldBe(date.ToString("d MMM yyyy"));
        DateDisplay.FormatDate((DateOnly?)date).ShouldBe(date.ToString("d MMM yyyy"));
    }

    [Fact]
    public void Date_display_returns_null_for_unset_optional_date()
    {
        DateDisplay.FormatDate((DateOnly?)null).ShouldBeNull();
    }

    [Fact]
    public void Date_display_uses_fallback_for_unset_optional_date()
    {
        DateDisplay.FormatOrFallback(null, "Select date").ShouldBe("Select date");
        DateDisplay.FormatOrFallback(new DateOnly(2021, 12, 31), "Select date")
            .ShouldBe(new DateOnly(2021, 12, 31).ToString("d MMM yyyy"));
    }
}
