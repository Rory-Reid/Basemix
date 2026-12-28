using System.Text.RegularExpressions;

namespace Basemix.Shared;

/// <summary>
/// Maps the shared ViewModel route strings onto native Shell routes.
/// </summary>
public static partial class RouteMap
{
    public static string Map(string uri)
    {
        if (uri == "/owners")
        {
            return "//owners";
        }

        if (uri == "/settings")
        {
            return "//settings";
        }

        if (uri == "/settings/death-reasons")
        {
            return "settings-death-reasons";
        }

        if (uri == "/stats")
        {
            return "//statistics";
        }

        if (uri == "/tools")
        {
            return "//tools";
        }

        if (uri == "/import/ratrecords")
        {
            return "import-ratrecords";
        }

        if (uri == "/rats")
        {
            return "//rats";
        }

        if (uri == "/litters")
        {
            return "//litters";
        }

        var ratUpdates = RatUpdatesPattern().Match(uri);
        if (ratUpdates.Success)
        {
            return $"rat-updates?id={ratUpdates.Groups[1].Value}";
        }

        var ratEdit = RatEditPattern().Match(uri);
        if (ratEdit.Success)
        {
            return $"rat-edit?id={ratEdit.Groups[1].Value}";
        }

        var ratProfile = RatProfilePattern().Match(uri);
        if (ratProfile.Success)
        {
            return $"rat?id={ratProfile.Groups[1].Value}";
        }

        var litterEdit = LitterEditPattern().Match(uri);
        if (litterEdit.Success)
        {
            return $"litter-edit?id={litterEdit.Groups[1].Value}";
        }

        var litterProfile = LitterProfilePattern().Match(uri);
        if (litterProfile.Success)
        {
            return $"litter?id={litterProfile.Groups[1].Value}";
        }

        var ownerEdit = OwnerEditPattern().Match(uri);
        if (ownerEdit.Success)
        {
            return $"owner-edit?id={ownerEdit.Groups[1].Value}";
        }

        var ownerProfile = OwnerProfilePattern().Match(uri);
        if (ownerProfile.Success)
        {
            return $"owner?id={ownerProfile.Groups[1].Value}";
        }

        throw new NotSupportedException($"No native route is configured for '{uri}' yet.");
    }

    [GeneratedRegex("^/rats/(\\d+)/updates$")]
    private static partial Regex RatUpdatesPattern();

    [GeneratedRegex("^/rats/(\\d+)/edit$")]
    private static partial Regex RatEditPattern();

    [GeneratedRegex("^/rats/(\\d+)$")]
    private static partial Regex RatProfilePattern();

    [GeneratedRegex("^/litters/(\\d+)/edit$")]
    private static partial Regex LitterEditPattern();

    [GeneratedRegex("^/litters/(\\d+)$")]
    private static partial Regex LitterProfilePattern();

    [GeneratedRegex("^/owners/(\\d+)/edit$")]
    private static partial Regex OwnerEditPattern();

    [GeneratedRegex("^/owners/(\\d+)$")]
    private static partial Regex OwnerProfilePattern();
}
