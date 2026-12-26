using System.Xml.Linq;
using Basemix.Lib.Pedigrees;

namespace Basemix.Tests;

public class PedigreeSvgGeneratorOrientationTests
{
    private static readonly XNamespace SvgNamespace = "http://www.w3.org/2000/svg";

    [Fact]
    public void Default_orientation_matches_left_to_right()
    {
        var root = CreateTree();

        var defaultSvg = GenerateSvg(root, PedigreeOrientation.LeftToRight);
        var explicitSvg = new PedigreeSvgGenerator().GenerateSvg(
            root, null, new DateOnly(2020, 1, 1), "Rattery", "Litter", "", false);

        Assert.Equal(defaultSvg, explicitSvg);
    }

    [Fact]
    public void Left_to_right_places_subject_left_of_parents_with_sire_above_dam()
    {
        var positions = GetPositions(PedigreeOrientation.LeftToRight);

        Assert.True(positions["Subject"].X < positions["Sire"].X);
        Assert.Equal(positions["Sire"].X, positions["Dam"].X);
        Assert.True(positions["Sire"].Y < positions["Dam"].Y);
    }

    [Fact]
    public void Right_to_left_places_subject_right_of_parents_with_sire_above_dam()
    {
        var positions = GetPositions(PedigreeOrientation.RightToLeft);

        Assert.True(positions["Subject"].X > positions["Sire"].X);
        Assert.Equal(positions["Sire"].X, positions["Dam"].X);
        Assert.True(positions["Sire"].Y < positions["Dam"].Y);
    }

    [Fact]
    public void Top_to_bottom_places_subject_above_parents_with_sire_left_of_dam()
    {
        var positions = GetPositions(PedigreeOrientation.TopToBottom);

        Assert.True(positions["Subject"].Y < positions["Sire"].Y);
        Assert.Equal(positions["Sire"].Y, positions["Dam"].Y);
        Assert.True(positions["Sire"].X < positions["Dam"].X);
        Assert.True(positions["Sire"].X < positions["Subject"].X);
        Assert.True(positions["Dam"].X > positions["Subject"].X);
    }

    [Fact]
    public void Bottom_to_top_places_subject_below_parents_with_sire_left_of_dam()
    {
        var positions = GetPositions(PedigreeOrientation.BottomToTop);

        Assert.True(positions["Subject"].Y > positions["Sire"].Y);
        Assert.Equal(positions["Sire"].Y, positions["Dam"].Y);
        Assert.True(positions["Sire"].X < positions["Dam"].X);
    }

    [Fact]
    public void Every_orientation_keeps_all_cells_within_the_page()
    {
        foreach (var orientation in Enum.GetValues<PedigreeOrientation>())
        {
            var document = XDocument.Parse(GenerateSvg(CreateTree(true), orientation));
            var rects = document.Descendants(SvgNamespace + "rect")
                .Skip(1)
                .Where(rect => rect.Attribute("x") != null)
                .Select(rect => new
                {
                    X = (double)rect.Attribute("x")!,
                    Y = (double)rect.Attribute("y")!,
                    Width = (double)rect.Attribute("width")!,
                    Height = (double)rect.Attribute("height")!
                })
                .ToList();

            Assert.NotEmpty(rects);
            Assert.All(rects, rect =>
            {
                Assert.True(rect.X >= 5, $"{orientation}: cell starts left of the page margin at x={rect.X}");
                Assert.True(rect.Y >= 5, $"{orientation}: cell starts above the page margin at y={rect.Y}");
                Assert.True(rect.X + rect.Width <= 292 + 0.001,
                    $"{orientation}: cell extends past the right margin at x={rect.X + rect.Width}");
                Assert.True(rect.Y + rect.Height <= 205 + 0.001,
                    $"{orientation}: cell extends past the bottom margin at y={rect.Y + rect.Height}");
            });
        }
    }

    private static Dictionary<string, (double X, double Y)> GetPositions(PedigreeOrientation orientation)
    {
        var document = XDocument.Parse(GenerateSvg(CreateTree(), orientation));
        return new[] {"Subject", "Sire", "Dam"}
            .ToDictionary(name => name, name => FindTextPosition(document, name));
    }

    private static (double X, double Y) FindTextPosition(XDocument document, string text)
    {
        var tspan = Assert.Single(
            document.Descendants(SvgNamespace + "tspan"),
            element => element.Value == text);
        return ((double)tspan.Attribute("x")!, (double)tspan.Attribute("y")!);
    }

    private static Node CreateTree(bool full = false)
    {
        var root = new Node
        {
            Name = "Subject",
            Sire = new Node {Name = "Sire"},
            Dam = new Node {Name = "Dam"}
        };

        if (full)
        {
            root.Sire.Sire = new Node {Name = "SireSire"};
            root.Sire.Dam = new Node {Name = "SireDam"};
            root.Dam.Sire = new Node {Name = "DamSire"};
            root.Dam.Dam = new Node {Name = "DamDam"};
        }

        return root;
    }

    private static string GenerateSvg(Node root, PedigreeOrientation orientation) =>
        new PedigreeSvgGenerator().GenerateSvg(
            root,
            null,
            new DateOnly(2020, 1, 1),
            "Rattery",
            "Litter",
            "",
            false,
            orientation);
}
