using Basemix.Lib.Rats;

namespace Basemix.Lib.Litters;

public enum BulkAddOffspringMode
{
    Unsexed = default,
    Sexed
}

public enum BulkAddOffspringOutcome
{
    Error = default,
    Success,
    ValidationFailed,
    LitterNotFound
}

public sealed record BulkAddOffspringRequest
{
    public BulkAddOffspringMode Mode { get; init; } = BulkAddOffspringMode.Unsexed;
    public int UnsexedCount { get; init; }
    public int Bucks { get; init; }
    public int Does { get; init; }
    public int Stillborn { get; init; }
    public bool UseBreederNamePrefix { get; init; } = true;
    public string? BreederName { get; init; }
}

public sealed record BulkAddOffspringResult
{
    public BulkAddOffspringOutcome Outcome { get; init; } = BulkAddOffspringOutcome.Error;
    public IReadOnlyList<Offspring> Offspring { get; init; } = Array.Empty<Offspring>();
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
    public int UnsexedCount { get; init; }
    public int BuckCount { get; init; }
    public int DoeCount { get; init; }
    public int AddedStillborn { get; init; }
    public int TotalStillborn { get; init; }

    public bool IsSuccess => this.Outcome == BulkAddOffspringOutcome.Success;
    public int CreatedCount => this.Offspring.Count;
}

public sealed record BulkAddOffspringItem(string Name, Sex? Sex);

public static class BulkAddOffspringValidator
{
    public const int MaxLiveRatsPerSubmission = 100;
    public const string TooManyLiveRatsError = "Live rats must be 100 or fewer per submission.";
    public const string StillbornTotalOverflowError = "Stillborn total cannot exceed 2147483647.";

    public static string? ValidateStillbornTotal(int existingStillborn, int addedStillborn) =>
        (long)existingStillborn + addedStillborn > int.MaxValue ? StillbornTotalOverflowError : null;

    public static IReadOnlyList<string> Validate(BulkAddOffspringRequest request)
    {
        var errors = new List<string>();
        long liveCount = 0;

        switch (request.Mode)
        {
            case BulkAddOffspringMode.Unsexed:
                if (request.UnsexedCount < 0)
                {
                    errors.Add("Unsexed count must be a whole number of 0 or more.");
                }
                else
                {
                    liveCount = request.UnsexedCount;
                }

                break;
            case BulkAddOffspringMode.Sexed:
                if (request.Bucks < 0)
                {
                    errors.Add("Bucks must be a whole number of 0 or more.");
                }

                if (request.Does < 0)
                {
                    errors.Add("Does must be a whole number of 0 or more.");
                }

                if (request.Bucks >= 0 && request.Does >= 0)
                {
                    liveCount = (long)request.Bucks + request.Does;
                }

                break;
            default:
                errors.Add("Choose unsexed offspring or bucks and does.");
                break;
        }

        if (liveCount > MaxLiveRatsPerSubmission)
        {
            errors.Add(TooManyLiveRatsError);
        }

        if (request.Stillborn < 0)
        {
            errors.Add("Stillborn must be a whole number of 0 or more.");
        }

        if (errors.Count == 0 && liveCount + request.Stillborn <= 0)
        {
            errors.Add("Enter at least one live rat or stillborn.");
        }

        return errors;
    }
}

public static class BulkAddOffspringNaming
{
    public static IReadOnlyList<BulkAddOffspringItem> Build(BulkAddOffspringRequest request, int existingOffspringCount)
    {
        var items = new List<BulkAddOffspringItem>();
        var nextNumber = existingOffspringCount + 1;

        if (request.Mode == BulkAddOffspringMode.Unsexed)
        {
            for (var i = 0; i < request.UnsexedCount; i++)
            {
                items.Add(new BulkAddOffspringItem(FormatName(request, "Rat", nextNumber++), null));
            }

            return items;
        }

        for (var i = 0; i < request.Bucks; i++)
        {
            items.Add(new BulkAddOffspringItem(FormatName(request, "Buck", nextNumber++), Sex.Buck));
        }

        for (var i = 0; i < request.Does; i++)
        {
            items.Add(new BulkAddOffspringItem(FormatName(request, "Doe", nextNumber++), Sex.Doe));
        }

        return items;
    }

    public static string FormatName(BulkAddOffspringRequest request, string role, int number)
    {
        var baseName = $"{role} {number}";
        if (!request.UseBreederNamePrefix || string.IsNullOrWhiteSpace(request.BreederName))
        {
            return baseName;
        }

        return $"{request.BreederName.Trim()} {baseName}";
    }
}
