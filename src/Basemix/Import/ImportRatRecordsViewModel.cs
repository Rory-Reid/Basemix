using System.Collections.ObjectModel;
using Basemix.Lib.Ingestion;
using Basemix.Lib.Ingestion.RatRecordsSpreadsheet;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;

namespace Basemix.Import;

public class ImportRatRecordsViewModel : PageViewModel, IInitializableViewModel
{
    private ILittersRepository LittersRepository { get; }
    private IRatsRepository RatsRepository { get; }
    private IOwnersRepository OwnersRepository { get; }
    private IFileService FileService { get; }

    public ImportRatRecordsViewModel(
        ILittersRepository littersRepository,
        IRatsRepository ratsRepository,
        IOwnersRepository ownersRepository,
        IFileService fileService)
    {
        this.LittersRepository = littersRepository;
        this.RatsRepository = ratsRepository;
        this.OwnersRepository = ownersRepository;
        this.FileService = fileService;
    }

    private RatRecords? loadedData;
    private ValidationResult? validationResult;
    private ImportSummaryDisplay summary = ImportSummaryDisplay.Empty;
    private ObservableCollection<ImportProblemItem> problems = new();
    private string? loadError;
    private string? ownerName;
    private bool importing;
    private bool imported;

    public RatRecords? LoadedData
    {
        get => this.loadedData;
        set
        {
            if (this.SetProperty(ref this.loadedData, value))
            {
                this.OnPropertyChanged(nameof(this.HasLoadedData));
                this.OnPropertyChanged(nameof(this.CanImport));
            }
        }
    }

    public ValidationResult? ValidationResult
    {
        get => this.validationResult;
        set
        {
            if (this.SetProperty(ref this.validationResult, value))
            {
                this.UpdateValidationDisplay();
            }
        }
    }

    public ImportSummaryDisplay Summary
    {
        get => this.summary;
        private set => this.SetProperty(ref this.summary, value);
    }

    public ObservableCollection<ImportProblemItem> Problems
    {
        get => this.problems;
        private set => this.SetProperty(ref this.problems, value);
    }

    public bool HasSummary => this.Summary.HasSummary;
    public bool HasProblems => this.Summary.HasProblems;
    public string ProblemsHeaderText => this.Summary.ProblemsHeaderText;
    public string RatsCountText => this.Summary.RatsCountText;
    public string LittersCountText => this.Summary.LittersCountText;
    public string OwnersCountText => this.Summary.OwnersCountText;

    public string? LoadError
    {
        get => this.loadError;
        set
        {
            if (this.SetProperty(ref this.loadError, value))
            {
                this.OnPropertyChanged(nameof(this.HasLoadError));
            }
        }
    }

    public bool HasLoadError => !string.IsNullOrEmpty(this.LoadError);

    public string? OwnerName
    {
        get => this.ownerName;
        set => this.SetProperty(ref this.ownerName, value);
    }

    public bool Importing
    {
        get => this.importing;
        set
        {
            if (this.SetProperty(ref this.importing, value))
            {
                this.OnPropertyChanged(nameof(this.CanImport));
            }
        }
    }

    public bool Imported
    {
        get => this.imported;
        set => this.SetProperty(ref this.imported, value);
    }

    public bool HasLoadedData => this.LoadedData != null;
    public bool CanImport => this.LoadedData != null && !this.Importing;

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
        this.Imported = false;
        this.LoadError = null;
        try
        {
            var mapper = new DataMapper();
            var data = mapper.Map(this.LoadedData!, new RatIngestionOptions { UserOwnerName = this.OwnerName });

            var importer = new Ingestor(this.LittersRepository, this.RatsRepository, this.OwnersRepository);
            await importer.Ingest(data);
            this.Imported = true;
        }
        catch (Exception e)
        {
            this.LoadError = $"Import failed: {e.Message}";
            throw;
        }
        finally
        {
            this.Importing = false;
        }
    }

    private void UpdateValidationDisplay()
    {
        var summary = ImportSummaryDisplay.From(this.ValidationResult);
        this.Summary = summary;
        this.Problems = new ObservableCollection<ImportProblemItem>(summary.Problems);
        this.OnPropertyChanged(nameof(this.HasSummary));
        this.OnPropertyChanged(nameof(this.HasProblems));
        this.OnPropertyChanged(nameof(this.ProblemsHeaderText));
        this.OnPropertyChanged(nameof(this.RatsCountText));
        this.OnPropertyChanged(nameof(this.LittersCountText));
        this.OnPropertyChanged(nameof(this.OwnersCountText));
    }
}
