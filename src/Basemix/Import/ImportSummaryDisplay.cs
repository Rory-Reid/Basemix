using Basemix.Lib.Ingestion.RatRecordsSpreadsheet;

namespace Basemix.Import;

/// <summary>
/// Pure presentation model for the Rat Records import summary. Owns count formatting, problem rows
/// and visibility flags so native pages can bind directly without code-behind label patching.
/// </summary>
public sealed record ImportSummaryDisplay
{
    public static ImportSummaryDisplay Empty { get; } = new();

    public bool HasSummary { get; init; }
    public string RatsCountText { get; init; } = string.Empty;
    public string LittersCountText { get; init; } = string.Empty;
    public string OwnersCountText { get; init; } = string.Empty;
    public bool HasProblems { get; init; }
    public string ProblemsHeaderText { get; init; } = string.Empty;
    public IReadOnlyList<ImportProblemItem> Problems { get; init; } = Array.Empty<ImportProblemItem>();

    public static ImportSummaryDisplay From(ValidationResult? result)
    {
        if (result == null)
        {
            return Empty;
        }

        var problems = result.Problems.Select(problem => new ImportProblemItem(problem.Message)).ToList();
        return new ImportSummaryDisplay
        {
            HasSummary = true,
            RatsCountText = result.NumberOfRatsToAdd.ToString(),
            LittersCountText = result.NumberOfLittersToAdd.ToString(),
            OwnersCountText = result.NumberOfOwnersToAdd.ToString(),
            HasProblems = problems.Count > 0,
            ProblemsHeaderText = problems.Count > 0
                ? $"The following {problems.Count} problems were noted:"
                : string.Empty,
            Problems = problems
        };
    }
}

public sealed record ImportProblemItem
{
    public ImportProblemItem(string message)
    {
        this.Message = message;
    }

    public string Message { get; }
    public string Text => $"• {this.Message}";
}
