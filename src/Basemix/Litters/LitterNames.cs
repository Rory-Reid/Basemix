using Basemix.Lib.Litters;

namespace Basemix.Litters;

public static class LitterNames
{
    public static string DisplayName(Litter litter)
    {
        if (!string.IsNullOrEmpty(litter.Name))
        {
            return litter.Name;
        }

        var hasDamName = !string.IsNullOrEmpty(litter.DamName);
        var hasSireName = !string.IsNullOrEmpty(litter.SireName);
        if (hasDamName && hasSireName)
        {
            return $"{litter.DamName} & {litter.SireName}'s litter";
        }

        if (hasDamName)
        {
            return $"{litter.DamName}'s litter";
        }

        if (hasSireName)
        {
            return $"{litter.SireName}'s litter";
        }

        return "Anonymous litter";
    }
}
