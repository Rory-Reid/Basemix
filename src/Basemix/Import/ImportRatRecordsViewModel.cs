using Basemix.Lib.Ingestion;
using Basemix.Lib.Ingestion.RatRecordsSpreadsheet;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Import;

public class ImportRatRecordsViewModel : ObservableObject, IInitializableViewModel
{
    public ILittersRepository LittersRepository { get; set; } = null!;
    public IRatsRepository RatsRepository { get; set; } = null!;
    public IOwnersRepository OwnersRepository { get; set; } = null!;
    public IFileService FileService { get; set; } = null!;

    public RatRecords? LoadedData { get; set; }
    public ValidationResult? ValidationResult { get; set; }
    public string? LoadError { get; set; }
    public string? OwnerName { get; set; }
    public bool Importing { get; set; } = false;
    public bool Imported { get; set; } = false;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task LoadSpreadsheet()
    {
        this.LoadedData = null;
        this.ValidationResult = null;
        this.LoadError = null;

        try
        {
            var result = await this.FileService.PickSpreadsheetAsync();

            if (result != null)
            {
                if (result.FileName.EndsWith("xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    await using var stream = await result.OpenReadAsync();
                    var parser = new Parser();
                    this.LoadedData = parser.ParseFile(stream);
                    var validator = new Validator();
                    this.ValidationResult = validator.Validate(this.LoadedData);
                }
            }
        }
        catch (Exception e)
        {
            this.LoadError = $"An unexpected error occurred: {e}";
        }
    }

    public async Task Import()
    {
        this.Importing = true;
        try
        {
            var mapper = new DataMapper();
            var data = mapper.Map(this.LoadedData!, new RatIngestionOptions { UserOwnerName = this.OwnerName });

            var importer = new Ingestor(this.LittersRepository, this.RatsRepository, this.OwnersRepository);
            await importer.Ingest(data);
            this.Imported = true;
        }
        finally
        {
            this.Importing = false;
        }
    }
}
