using Basemix.Lib.Litters;

namespace Basemix.Litters;

public static class BulkAddOffspringSummary
{
    public static string Preview(BulkAddOffspringRequest request) =>
        $"Will add {Describe(request.Mode, request.UnsexedCount, request.Bucks, request.Does, request.Stillborn)}.";

    public static string Saved(BulkAddOffspringResult result)
    {
        var summary = $"Added {Describe(
            result.UnsexedCount > 0 ? BulkAddOffspringMode.Unsexed : BulkAddOffspringMode.Sexed,
            result.UnsexedCount,
            result.BuckCount,
            result.DoeCount,
            result.AddedStillborn)}.";

        return result.AddedStillborn > 0
            ? $"{summary} Litter stillborn total is now {result.TotalStillborn}."
            : summary;
    }

    private static string Describe(BulkAddOffspringMode mode, int unsexed, int bucks, int does, int stillborn)
    {
        var parts = new List<string>();
        if (mode == BulkAddOffspringMode.Unsexed)
        {
            if (unsexed > 0)
            {
                parts.Add(Quantify(unsexed, "unsexed rat", "unsexed rats"));
            }
        }
        else
        {
            if (bucks > 0)
            {
                parts.Add(Quantify(bucks, "buck", "bucks"));
            }

            if (does > 0)
            {
                parts.Add(Quantify(does, "doe", "does"));
            }
        }

        if (stillborn > 0)
        {
            parts.Add(Quantify(stillborn, "stillborn", "stillborn"));
        }

        return JoinNatural(parts);
    }

    private static string Quantify(int count, string singular, string plural) =>
        $"{count} {(count == 1 ? singular : plural)}";

    private static string JoinNatural(IReadOnlyList<string> parts)
    {
        if (parts.Count == 0)
        {
            return "nothing";
        }

        if (parts.Count == 1)
        {
            return parts[0];
        }

        if (parts.Count == 2)
        {
            return $"{parts[0]} and {parts[1]}";
        }

        return $"{string.Join(", ", parts.Take(parts.Count - 1))} and {parts[^1]}";
    }
}
