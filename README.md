# Basemix

Basemix is a cross-platform application for rat breeders built using [dotnet MAUI](https://dotnet.microsoft.com/en-us/apps/maui). It is a hobbyist project and open to contributions/feedback.

Basemix is built specifically with UK breeders in mind and may not work well for the standards and practices of other breeders. It lets you manage data about your rats, litters, owners and other details, providing helpful estimates and statistics and other functions such as PDF pedigree generation. Data is kept entirely locally in a SQLite database, and can be backed up and restored on other devices easily.

## Tests

Run the test suite with `dotnet test`.

The net10 test project does not compile native-only app files (such as `MauiProgram.cs`, `Services/` and `Native/`). Verify the native UI target compiles with:

```sh
dotnet build src/Basemix/Basemix.csproj -f net11.0-maccatalyst -v q
```

The PDF rendering integration tests use Playwright and require Chromium to be installed once:

```sh
pwsh tests/Basemix.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
```

Rendered PDFs are kept in memory by default. To inspect them, enable output with:

```sh
BASEMIX_PEDIGREE_PDF_OUTPUT_DIR=1 dotnet test
```

This writes PDFs named after the test into `tests/Basemix.Tests/bin/<configuration>/<framework>/pedigree-pdfs`, which `dotnet clean` removes. Set `BASEMIX_PEDIGREE_PDF_OUTPUT_DIR` to a path instead of `1` to choose a different output directory.

