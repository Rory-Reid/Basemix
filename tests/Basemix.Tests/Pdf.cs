using System.Xml.Linq;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Rats;
using Basemix.Tests.sdk;
using Bogus;

namespace Basemix.Tests;

public class Pdf
{
    private readonly Faker faker = new();

    [Fact]
    public void Test_pedigree_generation()
    {
        var data = PedigreePdfTestDataFactory.Create(seed: 1);
        var svgGen = new PedigreeSvgGenerator();
        var html = svgGen.GenerateHtml(
            this.faker.CodedPedigree(),
            this.faker.PickNonDefault<Sex>(),
            this.faker.Date.RecentDateOnly(),
            data.RatteryName,
            data.LitterName,
            data.FooterText,
            true);

        Assert.NotEmpty(html);
        Assert.Contains("<svg", html);
        Assert.Contains(data.RatteryName, html);
        Assert.Contains("@font-face", html);
        Assert.Contains("data:font/ttf;base64,", html);
        Assert.Contains("font-family=\"Carlito, sans-serif\"", html);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Test_pedigree_generation_wraps_long_text(int depth)
    {
        var data = PedigreePdfTestDataFactory.Create(seed: 2);
        var root = new Node();
        var node = root;
        for (var i = 0; i < depth; i++)
        {
            node.Sire = new Node();
            node = node.Sire;
        }

        node.Name = data.Name;
        node.Variety = data.Variety;

        var svg = new PedigreeSvgGenerator().GenerateSvg(
            root, null, data.DateOfBirth, data.RatteryName, data.LitterName, data.FooterText, false);
        var document = XDocument.Parse(svg);
        var nameLines = WrappedLines(document, data.Name);
        var varietyLines = WrappedLines(document, data.Variety);

        if (depth == 0)
        {
            Assert.True(nameLines.Count > 1, "The name should wrap in the subject cell");
            Assert.True(varietyLines.Count > 1, "The variety should wrap in the subject cell");
        }

        Assert.All(nameLines.Concat(varietyLines), line =>
        {
            var width = (double)line.Attribute("textLength")!;
            var y = (double)line.Attribute("y")!;
            var cellHeight = 174 / Math.Pow(2, depth);

            Assert.True(width <= 53.4, $"Line '{line.Value}' is {width}mm wide");
            Assert.True(y > 23 && y < 23 + cellHeight, $"Line '{line.Value}' is outside its cell at y={y}");
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Test_pedigree_generation_splits_words_that_are_wider_than_a_cell(int depth)
    {
        var data = PedigreePdfTestDataFactory.Create(seed: 3);
        var name = PedigreePdfTestDataFactory.LongWord(seed: 4);
        var root = new Node();
        var node = root;
        for (var i = 0; i < depth; i++)
        {
            node.Sire = new Node();
            node = node.Sire;
        }

        node.Name = name;

        var svg = new PedigreeSvgGenerator().GenerateSvg(
            root, null, data.DateOfBirth, data.RatteryName, data.LitterName, data.FooterText, false);
        var document = XDocument.Parse(svg);
        XNamespace ns = "http://www.w3.org/2000/svg";
        var text = Assert.Single(document.Descendants(ns + "text"), element =>
            string.Concat(element.Elements(ns + "tspan").Select(line => line.Value)) == name);
        var lines = text.Elements(ns + "tspan").ToList();

        Assert.True(lines.Count > 1);
        var cellHeight = 174 / Math.Pow(2, depth);
        Assert.All(lines, line =>
        {
            Assert.False(string.IsNullOrEmpty(line.Value));
            Assert.True((double)line.Attribute("textLength")! <= 53.4);
            var y = (double)line.Attribute("y")!;
            Assert.True(y > 23 && y < 23 + cellHeight, $"Line '{line.Value}' is outside its cell at y={y}");
        });
    }

    private static List<XElement> WrappedLines(XDocument document, string value)
    {
        XNamespace ns = "http://www.w3.org/2000/svg";
        var text = Assert.Single(document.Descendants(ns + "text"), element =>
            string.Join(" ", element.Elements(ns + "tspan").Select(line => line.Value)) == value);
        return text.Elements(ns + "tspan").ToList();
    }
}
