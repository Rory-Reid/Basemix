using System.Runtime.CompilerServices;

namespace Basemix.Tests.sdk;

public static class PedigreePdfOutput
{
    private const string OutputDirectoryVariable = "BASEMIX_PEDIGREE_PDF_OUTPUT_DIR";
    private const string DefaultDirectoryName = "pedigree-pdfs";

    public static async Task WriteAsync(byte[] pdf, string? suffix = null, [CallerMemberName] string testName = "")
    {
        var directory = OutputDirectory();
        if (directory == null)
        {
            return;
        }

        Directory.CreateDirectory(directory);
        var fileStem = Sanitize(testName);
        if (!string.IsNullOrWhiteSpace(suffix))
        {
            fileStem += $"-{Sanitize(suffix)}";
        }

        await File.WriteAllBytesAsync(Path.Combine(directory, fileStem + ".pdf"), pdf);
    }

    private static string? OutputDirectory()
    {
        var configured = Environment.GetEnvironmentVariable(OutputDirectoryVariable);
        if (string.IsNullOrWhiteSpace(configured))
        {
            return null;
        }

        if (configured == "1" || string.Equals(configured, "true", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(AppContext.BaseDirectory, DefaultDirectoryName);
        }

        return configured;
    }

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(value
            .Select(character => invalid.Contains(character) || char.IsWhiteSpace(character) ? '-' : character)
            .ToArray());
    }
}
