using System.Data;

namespace Basemix.Lib;

public delegate IDbConnection GetDatabase();

public delegate string GetDatabasePath();

public delegate IDbConnection GetMediaDatabase();

public delegate string GetDataDirectory();

public delegate DateOnly NowDateOnly();

public delegate DateTimeOffset NowDateTimeOffset();

public delegate string DateSpanToString(DateOnly date1, DateOnly date2);

public delegate string RatAgeToString(DateOnly date1, DateOnly date2, int weeksBeforeMonths);

public static class Delegates
{
    public static string HumaniseDateSpan(DateOnly from, DateOnly to) =>
        HumaniseDateSpan(from, to, 0);

    public static string HumaniseDateSpan(DateOnly from, DateOnly to, int weeksBeforeMonths)
    {
        if (from > to)
        {
            (from, to) = (to, from);
        }

        var totalDays = to.DayNumber - from.DayNumber;
        if (weeksBeforeMonths > 0 && totalDays <= weeksBeforeMonths * 7)
        {
            return WeeksAndDays(totalDays);
        }

        if (totalDays == 0)
        {
            return "0 days";
        }
        
        var yearDiff = to.Year - from.Year;
        var monthDiff = to.Month - from.Month;
        var dayDiff = to.Day - from.Day;
        if (dayDiff < 0)
        {
            dayDiff += 30;
            monthDiff--;
        }
        
        if (monthDiff < 0)
        {
            monthDiff += 12;
            yearDiff--;
        }

        if (yearDiff > 0)
        {
            var years = $"{yearDiff} {Pluralise(yearDiff, "year", "years")}";
            if (monthDiff > 0)
            {
                
                return $"{years}, {monthDiff} {Pluralise(monthDiff, "month", "months")}";
            }

            return years;
        }
        
        if (monthDiff > 0)
        {
            var months = $"{monthDiff} {Pluralise(monthDiff, "month", "months")}";
            if (dayDiff > 0)
            {
                return $"{months}, {dayDiff} {Pluralise(dayDiff, "day", "days")}";
            }

            return months;
        }
        
        return $"{dayDiff} {Pluralise(dayDiff, "day", "days")}";
    }
    
    public static string WeeksAndDays(int days)
    {
        var weeks = days / 7;
        var remainingDays = days % 7;
        return $"{weeks} {Pluralise(weeks, "week", "weeks")}, {remainingDays} {Pluralise(remainingDays, "day", "days")}";
    }
    
    private static string Pluralise(int count, string singular, string plural) =>
        count == 1 ? singular : plural;
}
