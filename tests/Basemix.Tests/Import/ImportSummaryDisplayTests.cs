using Basemix.Import;
using Basemix.Lib.Ingestion.RatRecordsSpreadsheet;
using Shouldly;

namespace Basemix.Tests.Import;

public class ImportSummaryDisplayTests
{
    [Fact]
    public void No_validation_result_produces_empty_summary()
    {
        var display = ImportSummaryDisplay.From(null);

        display.HasSummary.ShouldBeFalse();
        display.RatsCountText.ShouldBeEmpty();
        display.LittersCountText.ShouldBeEmpty();
        display.OwnersCountText.ShouldBeEmpty();
        display.HasProblems.ShouldBeFalse();
        display.ProblemsHeaderText.ShouldBeEmpty();
        display.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void Validation_result_formats_counts_and_problem_rows()
    {
        var result = new ValidationResult(
            new[]
            {
                new ValidationProblem("Missing sex"),
                new ValidationProblem("Unknown owner")
            },
            NumberOfLittersToAdd: 2,
            NumberOfRatsToAdd: 5,
            NumberOfOwnersToAdd: 3);

        var display = ImportSummaryDisplay.From(result);

        display.HasSummary.ShouldBeTrue();
        display.RatsCountText.ShouldBe("5");
        display.LittersCountText.ShouldBe("2");
        display.OwnersCountText.ShouldBe("3");
        display.HasProblems.ShouldBeTrue();
        display.ProblemsHeaderText.ShouldBe("The following 2 problems were noted:");
        display.Problems.Count.ShouldBe(2);
        display.Problems[0].Message.ShouldBe("Missing sex");
        display.Problems[0].Text.ShouldBe("• Missing sex");
        display.Problems[1].Text.ShouldBe("• Unknown owner");
    }

    [Fact]
    public void Validation_result_without_problems_hides_problem_section()
    {
        var result = new ValidationResult(
            Array.Empty<ValidationProblem>(),
            NumberOfLittersToAdd: 0,
            NumberOfRatsToAdd: 1,
            NumberOfOwnersToAdd: 0);

        var display = ImportSummaryDisplay.From(result);

        display.HasSummary.ShouldBeTrue();
        display.HasProblems.ShouldBeFalse();
        display.ProblemsHeaderText.ShouldBeEmpty();
        display.Problems.ShouldBeEmpty();
    }
}
