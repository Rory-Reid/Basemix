using Basemix.Lib.Pedigrees;
using Basemix.Tests.sdk;
using Microsoft.Playwright;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Basemix.Tests.Integration;

public class PedigreePdfRenderingTests(PlaywrightFixture playwrightFixture) : IClassFixture<PlaywrightFixture>
{
    private const double PointsPerMillimetre = 72 / 25.4;

    [Fact]
    public async Task Long_text_stays_inside_the_subject_cell_in_the_rendered_pdf()
    {
        var data = PedigreePdfTestDataFactory.Create(seed: 101);
        await using var browserPage = await playwrightFixture.Browser.NewPageAsync();
        var pdf = await RenderPdf(browserPage, CreateHtml(data, 0, 0));
        await PedigreePdfOutput.WriteAsync(pdf);

        var words = AssertCellWords(pdf, data, 0, 0);
        var varietyWords = words.Where(word => data.VarietyWords.Contains(word.Text)).ToList();
        Assert.True(varietyWords.Select(word => Math.Round(word.BoundingBox.Bottom, 1)).Distinct().Count() > 1,
            "The variety should be rendered on multiple lines");

        var groupHeight = words.Max(word => word.BoundingBox.Top) - words.Min(word => word.BoundingBox.Bottom);
        Assert.True(groupHeight <= 40 * PointsPerMillimetre,
            $"The name and variety should remain compact, but occupied {groupHeight / PointsPerMillimetre:F1}mm");
    }

    [Fact]
    public async Task Long_text_stays_inside_every_pedigree_cell_in_rendered_pdfs()
    {
        var data = PedigreePdfTestDataFactory.Create(seed: 202);
        await using var browserPage = await playwrightFixture.Browser.NewPageAsync();
        var cellCount = 0;

        for (var col = 0; col < 5; col++)
        {
            for (var row = 0; row < 1 << col; row++)
            {
                var pdf = await RenderPdf(browserPage, CreateHtml(data, col, row));
                await PedigreePdfOutput.WriteAsync(pdf, $"cell-{col}-{row}");
                AssertCellWords(pdf, data, col, row);
                cellCount++;
            }
        }

        Assert.Equal(31, cellCount);
    }

    [Theory]
    [InlineData(PedigreeOrientation.LeftToRight)]
    [InlineData(PedigreeOrientation.RightToLeft)]
    [InlineData(PedigreeOrientation.TopToBottom)]
    [InlineData(PedigreeOrientation.BottomToTop)]
    public async Task Renders_subject_in_expected_cell_for_each_orientation(PedigreeOrientation orientation)
    {
        var root = new Node {Name = "Subject Rat", Variety = "Fancy Variety"};
        var html = new PedigreeSvgGenerator().GenerateHtml(
            root,
            null,
            new DateOnly(2020, 1, 1),
            "Rattery",
            "Litter",
            "Footer",
            false,
            orientation);
        await using var browserPage = await playwrightFixture.Browser.NewPageAsync();
        var pdf = await RenderPdf(browserPage, html);
        await PedigreePdfOutput.WriteAsync(pdf, orientation.ToString());

        using var document = PdfDocument.Open(pdf);
        var page = document.GetPage(1);
        Assert.Equal(1, document.NumberOfPages);
        Assert.Equal(297 * PointsPerMillimetre, page.Width, 0);
        Assert.Equal(210 * PointsPerMillimetre, page.Height, 0);

        var words = page.GetWords().ToList();
        foreach (var wordText in new[] {"Subject", "Rat", "Fancy", "Variety"})
        {
            var word = Assert.Single(words, candidate => candidate.Text == wordText);
            var box = word.BoundingBox;
            var centerX = (box.Left + box.Right) / 2 / PointsPerMillimetre;
            var centerY = 210 - (box.Top + box.Bottom) / 2 / PointsPerMillimetre;
            var cell = GetSubjectCell(orientation);
            Assert.True(
                centerX >= cell.Left && centerX <= cell.Right && centerY >= cell.Top && centerY <= cell.Bottom,
                $"{orientation}: '{wordText}' at ({centerX:F1}mm, {centerY:F1}mm) is outside " +
                $"the subject cell ({cell.Left}-{cell.Right}mm x {cell.Top}-{cell.Bottom}mm)");
        }
    }

    private static (double Left, double Top, double Right, double Bottom) GetSubjectCell(
        PedigreeOrientation orientation)
    {
        const double left = 5;
        const double right = 292;
        const double top = 23;
        const double bottom = 197;
        const double colWidth = (right - left) / 5;
        const double generationHeight = (bottom - top) / 5;

        return orientation switch
        {
            PedigreeOrientation.LeftToRight => (left, top, left + colWidth, bottom),
            PedigreeOrientation.RightToLeft => (right - colWidth, top, right, bottom),
            PedigreeOrientation.TopToBottom => (left, top, right, top + generationHeight),
            PedigreeOrientation.BottomToTop => (left, bottom - generationHeight, right, bottom),
            _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, null)
        };
    }

    private static string CreateHtml(PedigreePdfTestData data, int col, int row)
    {
        var root = new Node();
        var node = root;
        for (var bit = col - 1; bit >= 0; bit--)
        {
            if ((row & (1 << bit)) == 0)
            {
                node.Sire = new Node();
                node = node.Sire;
            }
            else
            {
                node.Dam = new Node();
                node = node.Dam;
            }
        }

        node.Name = data.Name;
        node.Variety = data.Variety;
        return new PedigreeSvgGenerator().GenerateHtml(
            root, null, data.DateOfBirth, data.RatteryName, data.LitterName, data.FooterText, false);
    }

    private static async Task<byte[]> RenderPdf(IPage browserPage, string html)
    {
        await browserPage.SetContentAsync(html);
        return await browserPage.PdfAsync(new PagePdfOptions
        {
            PreferCSSPageSize = true,
            PrintBackground = true
        });
    }

    private static List<Word> AssertCellWords(byte[] pdf, PedigreePdfTestData data, int col, int row)
    {
        using var document = PdfDocument.Open(pdf);
        var page = document.GetPage(1);
        var words = page.GetWords().Where(word => IsInCell(word, page.Height, col, row)).ToList();

        Assert.Equal(1, document.NumberOfPages);
        Assert.Equal(297 * PointsPerMillimetre, page.Width, 0);
        Assert.Equal(210 * PointsPerMillimetre, page.Height, 0);
        Assert.Equal(
            data.ExpectedWords.OrderBy(word => word),
            words.Select(word => word.Text).OrderBy(word => word));
        Assert.Contains(page.Letters, letter => letter.FontName.Contains("Carlito"));
        Assert.DoesNotContain(page.Letters, letter => letter.FontName.Contains("Arial"));
        Assert.All(words, word => AssertInsideCell(word, page.Height, col, row));

        var nameWords = words.Where(word => data.NameWords.Contains(word.Text)).ToList();
        var varietyWords = words.Where(word => data.VarietyWords.Contains(word.Text)).ToList();
        var nameBottom = nameWords.Min(word => word.BoundingBox.Bottom);
        var varietyTop = varietyWords.Max(word => word.BoundingBox.Top);
        Assert.True(nameBottom >= varietyTop,
            $"The name and variety overlap in cell ({col}, {row}): name bottom={nameBottom}pt, " +
            $"variety top={varietyTop}pt, fonts={string.Join(", ", page.Letters.Select(letter => letter.FontName).Distinct())}");

        return words;
    }

    private static bool IsInCell(Word word, double pageHeight, int col, int row)
    {
        const double colWidth = 287d / 5;
        var cellHeight = 174d / (1 << col);
        var cellLeft = 5 + col * colWidth;
        var cellRight = 5 + (col + 1) * colWidth;
        var cellTop = 23 + row * cellHeight;
        var cellBottom = cellTop + cellHeight;
        var box = word.BoundingBox;
        var centerX = (box.Left + box.Right) / 2;
        var centerY = (box.Top + box.Bottom) / 2;

        return centerX >= cellLeft * PointsPerMillimetre &&
               centerX <= cellRight * PointsPerMillimetre &&
               centerY <= pageHeight - cellTop * PointsPerMillimetre &&
               centerY >= pageHeight - cellBottom * PointsPerMillimetre;
    }

    private static void AssertInsideCell(Word word, double pageHeight, int col, int row)
    {
        const double colWidth = 287d / 5;
        var cellHeight = 174d / (1 << col);
        var cellLeft = 5 + col * colWidth + 2;
        var cellRight = 5 + (col + 1) * colWidth - 2;
        var cellTop = 23 + row * cellHeight;
        var cellBottom = cellTop + cellHeight;
        var box = word.BoundingBox;

        Assert.True(box.Left >= cellLeft * PointsPerMillimetre,
            $"'{word.Text}' crosses the left padding in cell ({col}, {row}) at {box.Left}pt");
        Assert.True(box.Right <= cellRight * PointsPerMillimetre,
            $"'{word.Text}' crosses the right padding in cell ({col}, {row}) at {box.Right}pt");
        Assert.True(box.Top <= pageHeight - cellTop * PointsPerMillimetre,
            $"'{word.Text}' crosses the top border in cell ({col}, {row}) at {box.Top}pt");
        Assert.True(box.Bottom >= pageHeight - cellBottom * PointsPerMillimetre,
            $"'{word.Text}' crosses the bottom border in cell ({col}, {row}) at {box.Bottom}pt");
    }
}
