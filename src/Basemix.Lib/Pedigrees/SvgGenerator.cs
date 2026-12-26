using System.Globalization;
using System.Text;
using Basemix.Lib.Rats;
using SkiaSharp;

namespace Basemix.Lib.Pedigrees;

public class PedigreeSvgGenerator
{
    // A4 landscape in mm: 297 x 210
    // We work in a coordinate system that maps to these dimensions
    private const double PageWidth = 297;
    private const double PageHeight = 210;
    private const double Margin = 5;
    private const double HeaderHeight = 10;
    private const double SubheaderHeight = 8;
    private const double FooterHeight = 8;

    private const string BuckColour = "#0a53be";
    private const string DoeColour = "#d63384";
    private const string HeaderBg = "#e8e8e8";
    private const string CellBorderColour = "#000000";

    public string GenerateHtml(
        Node root,
        Sex? ratSex,
        DateOnly? dateOfBirth,
        string? ratteryName,
        string? litterName,
        string? footerText,
        bool showSex,
        PedigreeOrientation orientation = PedigreeOrientation.LeftToRight)
    {
        return
            $$"""
              <!DOCTYPE html>
              <html lang="en">
              <head>
                <meta charset="utf-8" />
                  <title>{{root.Name}} Pedigree</title>
                  <style>
                      @font-face {
                          font-family: '{{PedigreeFont.FamilyName}}';
                          src: url(data:font/ttf;base64,{{PedigreeFont.Base64}}) format('truetype');
                          font-style: normal;
                          font-weight: 400;
                      }
                      @page { size: A4 landscape; margin: 0; }
                      html { margin: 0; padding: 0; }
                      body { margin: 0; padding: 0; width: 297mm; height: 210mm; overflow: hidden; page-break-after: avoid; }
                      svg { display: block; width: 297mm; height: 210mm; }
                  </style>
              </head>
              <body>
                  {{this.GenerateSvg(root, ratSex, dateOfBirth, ratteryName, litterName, footerText, showSex, orientation)}}
              </body>
              </html>
              """;
    }

    public string GenerateSvg(
        Node root,
        Sex? ratSex,
        DateOnly? dateOfBirth,
        string? ratteryName,
        string? litterName,
        string? footerText,
        bool showSex,
        PedigreeOrientation orientation = PedigreeOrientation.LeftToRight)
    {
        var nullNode = new Node {Name = "-", Variety = string.Empty};

        const double treeTop = Margin + HeaderHeight + SubheaderHeight;
        const double treeHeight = PageHeight - treeTop - FooterHeight - Margin;
        const double treeWidth = PageWidth - (2 * Margin);
        var layout = new PedigreeLayout(orientation, treeTop, Margin, treeWidth, treeHeight);

        var sb = new StringBuilder();
        sb.AppendLine(
            FormattableString.Invariant(
                $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {PageWidth} {PageHeight}">"""));

        // Background
        sb.AppendLine($"""<rect width="{PageWidth}" height="{PageHeight}" fill="white"/>""");

        // Header - Rattery Name
        DrawRect(sb, Margin, Margin, treeWidth, HeaderHeight, HeaderBg, CellBorderColour);
        DrawText(sb, Margin + treeWidth / 2, Margin + HeaderHeight / 2, Escape(ratteryName ?? ""), 5, true, "black",
            "middle");

        // Subheader - Litter Name
        const double shy = Margin + HeaderHeight;
        DrawRect(sb, Margin, shy, treeWidth, SubheaderHeight, HeaderBg, CellBorderColour);
        DrawText(sb, Margin + treeWidth / 2, shy + SubheaderHeight / 2, Escape(litterName ?? ""), 3.5, false, "black",
            "middle");

        // Pedigree cells - structured as 5 columns x 16 rows with merging
        // Column 0: Subject (spans all 16 rows)
        // Column 1: Parents (span 8 rows each)
        // Column 2: Grandparents (span 4 rows each)
        // Column 3: Great-grandparents (span 2 rows each)
        // Column 4: Great-great-grandparents (1 row each)

        // Each ancestor occupies TWO visual slots: top = name (bold), bottom = variety

        // Define all cells: (col, startRow, rowSpan, node, isSire, isNameRow)
        // The PDF layout splits each ancestor into a "top block" (name) and "bottom block" (variety)
        // except for the rightmost column where each row is one slot

        // Column 0: Subject
        DrawPedigreeCell(sb, 0, 0, 16, layout,
            root.Name ?? "Unnamed", VarietyText(root, showSex, ratSex), "black");

        // Column 1: Sire (rows 0-7), Dam (rows 8-15)
        var s = root.Sire ?? nullNode;
        var d = root.Dam ?? nullNode;
        DrawAncestorPair(sb, 1, 0, 8, s, true, showSex, layout);
        DrawAncestorPair(sb, 1, 8, 8, d, false, showSex, layout);

        // Column 2: Grandparents (4 rows each)
        var ss = root.Sire?.Sire ?? nullNode;
        var sd = root.Sire?.Dam ?? nullNode;
        var ds = root.Dam?.Sire ?? nullNode;
        var dd = root.Dam?.Dam ?? nullNode;
        DrawAncestorPair(sb, 2, 0, 4, ss, true, showSex, layout);
        DrawAncestorPair(sb, 2, 4, 4, sd, false, showSex, layout);
        DrawAncestorPair(sb, 2, 8, 4, ds, true, showSex, layout);
        DrawAncestorPair(sb, 2, 12, 4, dd, false, showSex, layout);

        // Column 3: Great-grandparents (2 rows each)
        var sss = root.Sire?.Sire?.Sire ?? nullNode;
        var ssd = root.Sire?.Sire?.Dam ?? nullNode;
        var sds = root.Sire?.Dam?.Sire ?? nullNode;
        var sdd = root.Sire?.Dam?.Dam ?? nullNode;
        var dss = root.Dam?.Sire?.Sire ?? nullNode;
        var dsd = root.Dam?.Sire?.Dam ?? nullNode;
        var dds = root.Dam?.Dam?.Sire ?? nullNode;
        var ddd = root.Dam?.Dam?.Dam ?? nullNode;
        DrawAncestorPair(sb, 3, 0, 2, sss, true, showSex, layout);
        DrawAncestorPair(sb, 3, 2, 2, ssd, false, showSex, layout);
        DrawAncestorPair(sb, 3, 4, 2, sds, true, showSex, layout);
        DrawAncestorPair(sb, 3, 6, 2, sdd, false, showSex, layout);
        DrawAncestorPair(sb, 3, 8, 2, dss, true, showSex, layout);
        DrawAncestorPair(sb, 3, 10, 2, dsd, false, showSex, layout);
        DrawAncestorPair(sb, 3, 12, 2, dds, true, showSex, layout);
        DrawAncestorPair(sb, 3, 14, 2, ddd, false, showSex, layout);

        // Column 4: Great-great-grandparents (1 row each)
        // These are special: each gets a single row, name and variety squeezed in
        var ggParents = new (Node node, bool isSire)[]
        {
            (root.Sire?.Sire?.Sire?.Sire ?? nullNode, true),
            (root.Sire?.Sire?.Sire?.Dam ?? nullNode, false),
            (root.Sire?.Sire?.Dam?.Sire ?? nullNode, true),
            (root.Sire?.Sire?.Dam?.Dam ?? nullNode, false),
            (root.Sire?.Dam?.Sire?.Sire ?? nullNode, true),
            (root.Sire?.Dam?.Sire?.Dam ?? nullNode, false),
            (root.Sire?.Dam?.Dam?.Sire ?? nullNode, true),
            (root.Sire?.Dam?.Dam?.Dam ?? nullNode, false),
            (root.Dam?.Sire?.Sire?.Sire ?? nullNode, true),
            (root.Dam?.Sire?.Sire?.Dam ?? nullNode, false),
            (root.Dam?.Sire?.Dam?.Sire ?? nullNode, true),
            (root.Dam?.Sire?.Dam?.Dam ?? nullNode, false),
            (root.Dam?.Dam?.Sire?.Sire ?? nullNode, true),
            (root.Dam?.Dam?.Sire?.Dam ?? nullNode, false),
            (root.Dam?.Dam?.Dam?.Sire ?? nullNode, true),
            (root.Dam?.Dam?.Dam?.Dam ?? nullNode, false),
        };

        for (var i = 0; i < 16; i++)
        {
            var (node, isSire) = ggParents[i];
            DrawSingleRowCell(sb, 4, i, node, isSire, showSex, layout);
        }

        // Footer
        const double fy = treeTop + treeHeight;
        DrawRect(sb, Margin, fy, treeWidth, FooterHeight, HeaderBg, CellBorderColour);
        var footerContent = $"Date of birth: {dateOfBirth.ToLocalizedPdfString()} {footerText ?? ""}".Trim();
        DrawText(sb, Margin + 2, fy + FooterHeight / 2, Escape(footerContent), 2.8, false, "black", "start");

        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static void DrawAncestorPair(StringBuilder sb, int col, int startRow, int rowSpan, Node node, bool isSire,
        bool showSex, PedigreeLayout layout)
    {
        DrawPedigreeCell(sb, col, startRow, rowSpan, layout, node.Name ?? "-",
            VarietyText(node, showSex, isSire ? Sex.Buck : Sex.Doe), isSire ? BuckColour : DoeColour);
    }

    private const double CellHorizontalPadding = 2;
    private const double LineHeight = 1.2;

    private static void DrawSingleRowCell(StringBuilder sb, int col, int row, Node node, bool isSire, bool showSex,
        PedigreeLayout layout)
    {
        var cell = layout.GetCell(col, row, 1);
        var fontSize = Math.Min(2.2, cell.Height * 0.35);

        DrawRect(sb, cell.X, cell.Y, cell.Width, cell.Height, "white", CellBorderColour);
        DrawCellText(sb, cell.X + cell.Width / 2, cell.Y, cell.Width, cell.Height, node.Name ?? "-",
            VarietyText(node, showSex, isSire ? Sex.Buck : Sex.Doe), fontSize, fontSize * 0.85,
            isSire ? BuckColour : DoeColour, 0.35, 0.72, cell.Height * 0.38, cell.Height * 0.38);
    }

    private static void DrawPedigreeCell(StringBuilder sb, int col, int startRow, int rowSpan, PedigreeLayout layout,
        string name, string variety, string nameColour)
    {
        var cell = layout.GetCell(col, startRow, rowSpan);
        var nameFontSize = Math.Min(3.2, cell.Height * 0.15);
        var varietyFontSize = Math.Min(2.8, cell.Height * 0.12);
        if (col == 0)
        {
            nameFontSize = layout.IsVertical ? 4 : Math.Min(4, cell.Height * 0.08);
            varietyFontSize = layout.IsVertical ? 3.2 : Math.Min(3.2, cell.Height * 0.06);
        }

        DrawRect(sb, cell.X, cell.Y, cell.Width, cell.Height, "white", CellBorderColour);
        DrawCellText(sb, cell.X + cell.Width / 2, cell.Y, cell.Width, cell.Height, name, variety, nameFontSize,
            varietyFontSize, nameColour, 0.42, 0.58, cell.Height * 0.30, cell.Height * 0.30);
    }

    private static void DrawCellText(StringBuilder sb, double x, double y, double width, double height, string name,
        string variety, double nameFontSize, double varietyFontSize, string nameColour, double namePosition,
        double varietyPosition, double maxNameHeight, double maxVarietyHeight)
    {
        var maxWidth = width - 2 * CellHorizontalPadding;
        var nameLayout = CreateTextLayout(name, nameFontSize, true, maxWidth, maxNameHeight);
        var varietyLayout = CreateTextLayout(variety, varietyFontSize, false, maxWidth, maxVarietyHeight);
        var nameY = y + height * namePosition;
        var varietyY = y + height * varietyPosition;

        if (nameLayout.Lines.Count > 0 && varietyLayout.Lines.Count > 0)
        {
            var gap = Math.Min(1.5, height * 0.075);
            var requiredSeparation = nameLayout.Height / 2 + gap + varietyLayout.Height / 2;
            if (requiredSeparation > varietyY - nameY)
            {
                var midpoint = (nameY + varietyY) / 2;
                nameY = midpoint - requiredSeparation / 2;
                varietyY = midpoint + requiredSeparation / 2;
            }
        }

        DrawTextLayout(sb, x, nameY, nameLayout, true, nameColour);
        DrawTextLayout(sb, x, varietyY, varietyLayout, false, "black");
    }

    private static TextLayout CreateTextLayout(string text, double fontSize, bool bold, double maxWidth,
        double maxHeight)
    {
        var lines = WrapText(text, maxWidth, fontSize, bold);
        var fittedFontSize = lines.Count == 0
            ? fontSize
            : Math.Min(fontSize, maxHeight / (lines.Count * LineHeight));
        return new TextLayout(lines, fittedFontSize, lines.Count * fittedFontSize * LineHeight);
    }

    private static void DrawTextLayout(StringBuilder sb, double x, double y, TextLayout layout, bool bold,
        string colour)
    {
        if (layout.Lines.Count == 0)
        {
            return;
        }

        var lineHeight = layout.FontSize * LineHeight;
        var firstLineY = y - (layout.Lines.Count - 1) * lineHeight / 2;
        var weight = bold ? "font-weight=\"bold\"" : "";

        sb.AppendLine(FormattableString.Invariant(
            $"""
             <text x="{x:F2}" y="{y:F2}" font-size="{layout.FontSize:F2}"
                   font-family="{PedigreeFont.FamilyName}, sans-serif" fill="{colour}"
                   text-anchor="middle" dominant-baseline="central" {weight}>
             """));

        for (var i = 0; i < layout.Lines.Count; i++)
        {
            var lineY = firstLineY + i * lineHeight;
            var lineWidth = MeasureText(layout.Lines[i], layout.FontSize, bold);
            sb.AppendLine(FormattableString.Invariant(
                $"""
                     <tspan x="{x:F2}" y="{lineY:F2}" textLength="{lineWidth:F2}"
                            lengthAdjust="spacingAndGlyphs">{Escape(layout.Lines[i])}</tspan>
                 """));
        }

        sb.AppendLine("</text>");
    }

    private record TextLayout(List<string> Lines, double FontSize, double Height);

    private readonly record struct CellRect(double X, double Y, double Width, double Height);

    private readonly record struct PedigreeLayout(
        PedigreeOrientation Orientation,
        double TreeTop,
        double Margin,
        double TreeWidth,
        double TreeHeight)
    {
        public bool IsVertical => this.Orientation is PedigreeOrientation.TopToBottom or PedigreeOrientation.BottomToTop;

        private double ColumnWidth => this.TreeWidth / 5;
        private double RowHeight => this.TreeHeight / 16;
        private double SlotWidth => this.TreeWidth / 16;
        private double GenerationHeight => this.TreeHeight / 5;

        public CellRect GetCell(int col, int startRow, int rowSpan)
        {
            if (this.IsVertical)
            {
                var x = this.Margin + startRow * this.SlotWidth;
                var generation = this.Orientation == PedigreeOrientation.TopToBottom ? col : 4 - col;
                var y = this.TreeTop + generation * this.GenerationHeight;
                return new CellRect(x, y, rowSpan * this.SlotWidth, this.GenerationHeight);
            }

            var column = this.Orientation == PedigreeOrientation.RightToLeft ? 4 - col : col;
            var horizontalX = this.Margin + column * this.ColumnWidth;
            var horizontalY = this.TreeTop + startRow * this.RowHeight;
            return new CellRect(horizontalX, horizontalY, this.ColumnWidth, rowSpan * this.RowHeight);
        }
    }

    private static List<string> WrapText(string text, double maxWidth, double fontSize, bool bold)
    {
        var lines = new List<string>();
        var currentLine = string.Empty;

        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = string.IsNullOrEmpty(currentLine) ? word : $"{currentLine} {word}";
            if (MeasureText(candidate, fontSize, bold) <= maxWidth)
            {
                currentLine = candidate;
                continue;
            }

            if (!string.IsNullOrEmpty(currentLine))
            {
                lines.Add(currentLine);
                currentLine = string.Empty;
            }

            if (MeasureText(word, fontSize, bold) <= maxWidth)
            {
                currentLine = word;
                continue;
            }

            var wordParts = SplitLongWord(word, maxWidth, fontSize, bold);
            lines.AddRange(wordParts.Take(wordParts.Count - 1));
            currentLine = wordParts[^1];
        }

        if (!string.IsNullOrEmpty(currentLine))
        {
            lines.Add(currentLine);
        }

        return lines;
    }

    private static List<string> SplitLongWord(string word, double maxWidth, double fontSize, bool bold)
    {
        var parts = new List<string>();
        var currentPart = new StringBuilder();
        var textElements = StringInfo.GetTextElementEnumerator(word);

        while (textElements.MoveNext())
        {
            var textElement = textElements.GetTextElement();
            var candidate = currentPart + textElement;
            if (currentPart.Length > 0 && MeasureText(candidate, fontSize, bold) > maxWidth)
            {
                parts.Add(currentPart.ToString());
                currentPart.Clear();
            }

            currentPart.Append(textElement);
        }

        if (currentPart.Length > 0)
        {
            parts.Add(currentPart.ToString());
        }

        return parts;
    }

    private static double MeasureText(string text, double fontSize, bool bold)
    {
        using var font = PedigreeFont.CreateFont((float)fontSize, bold);
        return font.MeasureText(text);
    }

    private static void DrawRect(StringBuilder sb, double x, double y, double w, double h, string fill, string stroke)
    {
        sb.AppendLine(FormattableString.Invariant(
            $"""
             <rect x="{x:F2}" y="{y:F2}" width="{w:F2}" height="{h:F2}"
                   fill="{fill}" stroke="{stroke}" stroke-width="0.3"/>
             """));
    }

    private static void DrawText(StringBuilder sb, double x, double y, string text, double fontSize, bool bold,
        string colour, string anchor)
    {
        var weight = bold ? "font-weight=\"bold\"" : "";
        sb.AppendLine(FormattableString.Invariant(
            $"""
             <text x="{x:F2}" y="{y:F2}" font-size="{fontSize:F1}"
                   font-family="{PedigreeFont.FamilyName}, sans-serif" fill="{colour}"
                   text-anchor="{anchor}" dominant-baseline="central" {weight}>
                 {text}
             </text>
             """));
    }

    private static string VarietyText(Node node, bool showSex, Sex? sex)
    {
        var varietyParts = new List<string>();
        if (showSex && sex != null)
        {
            varietyParts.Add($"({sex.ToString()})");
        }

        if (!string.IsNullOrEmpty(node.Variety))
        {
            varietyParts.Add(node.Variety);
        }

        return string.Join(" ", varietyParts);
    }

    private static string Escape(string text) =>
        text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;");
}