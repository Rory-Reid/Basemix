using Basemix.Lib.OwnerUpdates;
using Basemix.Shared;

namespace Basemix.OwnerUpdates;

/// <summary>
/// Pure display item for an owner update in native lists. Owns date formatting so pages do not
/// compute display text in code-behind or converters.
/// </summary>
public sealed record OwnerUpdateListItem(long Id, string DateText, string Text)
{
    public OwnerUpdateListItem(OwnerUpdate update)
        : this(
            update.Id.IsAnonymous ? 0 : update.Id.Value,
            FormatDate(update.Date),
            update.Text)
    {
    }

    public static string FormatDate(DateOnly? date) =>
        DateDisplay.FormatOrFallback(date, "No date");
}
