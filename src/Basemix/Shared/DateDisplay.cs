using System.Globalization;

namespace Basemix.Shared;

/// <summary>
/// Single native date format shared by display DTOs, date fields and converters.
/// The classic Razor UI keeps its own localized formatting.
/// </summary>
public static class DateDisplay
{
    public const string Format = "d MMM yyyy";

    public static string FormatDate(DateOnly date) =>
        date.ToString(Format, CultureInfo.CurrentCulture);

    public static string? FormatDate(DateOnly? date) =>
        date is { } value ? FormatDate(value) : null;

    public static string FormatOrFallback(DateOnly? date, string fallback) =>
        date is { } value ? FormatDate(value) : fallback;
}
