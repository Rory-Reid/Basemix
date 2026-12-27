namespace Basemix.Lib.OwnerUpdates;

public record RatOwnerUpdates(string? RatName, List<OwnerUpdate> Updates);

public enum GetRatOwnerUpdatesResult
{
    Error = default,
    Success,
    RatNotFound
}

public record RatOwnerUpdatesResult(GetRatOwnerUpdatesResult Result, RatOwnerUpdates? OwnerUpdates)
{
    public static RatOwnerUpdatesResult Found(RatOwnerUpdates updates) =>
        new(GetRatOwnerUpdatesResult.Success, updates);

    public static RatOwnerUpdatesResult RatNotFound() =>
        new(GetRatOwnerUpdatesResult.RatNotFound, null);
}
