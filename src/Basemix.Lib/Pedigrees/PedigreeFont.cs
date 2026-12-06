using SkiaSharp;

namespace Basemix.Lib.Pedigrees;

internal static class PedigreeFont
{
    public const string FamilyName = "Carlito";

    private static readonly byte[] Data = LoadData();
    private static readonly SKData SkData = SKData.CreateCopy(Data);
    private static readonly SKTypeface Typeface = SKTypeface.FromData(SkData)
        ?? throw new InvalidOperationException("Could not load the embedded pedigree font");

    public static string Base64 { get; } = Convert.ToBase64String(Data);

    public static SKFont CreateFont(float fontSize, bool bold) => new(Typeface, fontSize) {Embolden = bold};

    private static byte[] LoadData()
    {
        var assembly = typeof(PedigreeFont).Assembly;
        using var stream = assembly.GetManifestResourceStream("Basemix.Lib.Resources.Carlito-Regular.ttf")
            ?? throw new InvalidOperationException("Could not find the embedded pedigree font");
        using var data = new MemoryStream();
        stream.CopyTo(data);
        return data.ToArray();
    }
}
