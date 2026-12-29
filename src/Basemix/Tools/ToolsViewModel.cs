using System.IO.Compression;
using Basemix.Db;
using Basemix.Lib;
using Basemix.Lib.Persistence;
using Basemix.Shared;

namespace Basemix.Tools;

public class ToolsViewModel : ConfirmingViewModel, IInitializableViewModel, IDisposable
{
    private GetDataDirectory GetDataDirectory { get; }
    private GetDatabasePath GetDatabasePath { get; }
    private Migrator Migrator { get; }
    private MediaMigrator MediaMigrator { get; }
    public ErrorContext ErrorContext { get; }
    private IFileService FileService { get; }
    private INavigator Nav { get; }

    public ToolsViewModel(
        GetDataDirectory getDataDirectory,
        GetDatabasePath getDatabasePath,
        Migrator migrator,
        MediaMigrator mediaMigrator,
        ErrorContext errorContext,
        IFileService fileService,
        INavigator nav)
    {
        this.GetDataDirectory = getDataDirectory;
        this.GetDatabasePath = getDatabasePath;
        this.Migrator = migrator;
        this.MediaMigrator = mediaMigrator;
        this.ErrorContext = errorContext;
        this.FileService = fileService;
        this.Nav = nav;
    }

    private readonly CancellationTokenSource cts = new();
    private bool initialized;
    private bool dangerZoneEnabled;
    private string dbPath = "ERROR";
    private string dbDir = "ERROR";
    private bool dbModified;
    private string? errorMessage;
    private bool? lastOperationSucceeded;

    public bool DangerZoneEnabled
    {
        get => this.dangerZoneEnabled;
        set => this.SetProperty(ref this.dangerZoneEnabled, value);
    }

    public string DbPath
    {
        get => this.dbPath;
        private set => this.SetProperty(ref this.dbPath, value);
    }

    public string DbDir
    {
        get => this.dbDir;
        private set => this.SetProperty(ref this.dbDir, value);
    }

    public bool DbModified
    {
        get => this.dbModified;
        private set => this.SetProperty(ref this.dbModified, value);
    }

    /// <summary>
    /// Observable snapshot of <see cref="ErrorContext.LastError"/> so native bindings update when
    /// operations record or refresh errors.
    /// </summary>
    public string? ErrorMessage
    {
        get => this.errorMessage;
        private set
        {
            if (this.SetProperty(ref this.errorMessage, value))
            {
                this.OnPropertyChanged(nameof(this.HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(this.ErrorMessage);

    /// <summary>
    /// Explicit outcome of the last export/load operation: <c>null</c> when cancelled/no-op,
    /// <c>true</c> on success and <c>false</c> on failure. Avoids inferring outcomes by diffing
    /// <see cref="ErrorContext.LastError"/> strings.
    /// </summary>
    public bool? LastOperationSucceeded
    {
        get => this.lastOperationSucceeded;
        private set => this.SetProperty(ref this.lastOperationSucceeded, value);
    }

    public Task InitializeAsync()
    {
        if (!this.initialized)
        {
            this.DbPath = this.GetDatabasePath();
            this.DbDir = this.GetDataDirectory();
            this.initialized = true;
        }

        this.SyncError();
        return Task.CompletedTask;
    }

    public Task OpenImport() => this.Nav.NavigateToAsync("/import/ratrecords");

    public ConfirmationPrompt RecreateDatabasePrompt => new(
        "Delete and re-create database?",
        "This will permanently delete your database, including all rats, litters, owners and settings, " +
        "and create a new empty database. Any photos stored alongside it will also be deleted. " +
        "This cannot be undone. Export a backup first if you might need your data.",
        "Delete database");

    public void RequestRecreateDatabase()
    {
        if (!File.Exists(this.DbPath) || !this.DangerZoneEnabled)
        {
            return;
        }

        this.RequestConfirmation(this.RecreateDatabasePrompt, this.RecreateDatabase);
    }

    public Task RecreateDatabase()
    {
        var mediaDbPath = BasemixData.GetDbFilePath(BasemixData.MediaDbName);

        File.Delete(this.DbPath);
        if (File.Exists(mediaDbPath))
        {
            File.Delete(mediaDbPath);
        }

        this.Migrator.Start();
        this.MediaMigrator.Start();
        this.DbModified = true;
        return Task.CompletedTask;
    }

    public async Task ExportDb()
    {
        this.LastOperationSucceeded = null;
        try
        {
            var mediaDbPath = BasemixData.GetDbFilePath(BasemixData.MediaDbName);
            var tempZipPath = Path.Combine(this.FileService.CacheDirectory, "basemix-backup.zip");

            if (File.Exists(tempZipPath))
            {
                File.Delete(tempZipPath);
            }

            await Task.Run(() =>
            {
                using var zip = ZipFile.Open(tempZipPath, ZipArchiveMode.Create);
                zip.CreateEntryFromFile(this.DbPath, BasemixData.StandardDbName);
                if (File.Exists(mediaDbPath))
                {
                    zip.CreateEntryFromFile(mediaDbPath, BasemixData.MediaDbName);
                }
            });

            await this.FileService.SaveBackupAsync(tempZipPath, "basemix-backup.zip", this.cts.Token);
            this.LastOperationSucceeded = true;
        }
        catch (Exception e)
        {
            this.LastOperationSucceeded = false;
            this.ErrorContext.LastError = e.ToString();
        }
        finally
        {
            this.SyncError();
        }
    }

    public async Task LoadDb()
    {
        var mediaDbPath = BasemixData.GetDbFilePath(BasemixData.MediaDbName);
        var backupDbPath = Path.Combine(this.DbDir, "backup.sqlite3");
        var backupMediaDbPath = Path.Combine(this.DbDir, "backup-media.sqlite3");
        this.LastOperationSucceeded = null;
        try
        {
            var file = await this.FileService.PickBackupAsync();

            if (file == null)
            {
                return;
            }

            var isZip = await IsValidZipFile(file.FullPath);
            var isSqlite = !isZip && await IsValidSqliteFile(file.FullPath);

            if (!isZip && !isSqlite)
            {
                this.LastOperationSucceeded = false;
                this.ErrorContext.LastError = "The selected file is not a valid backup. Please select a .zip backup or a .sqlite database file.";
                return;
            }

            // Back up existing databases
            if (File.Exists(backupDbPath))
            {
                File.Delete(backupDbPath);
            }

            if (File.Exists(backupMediaDbPath))
            {
                File.Delete(backupMediaDbPath);
            }

            File.Move(this.DbPath, backupDbPath);
            if (File.Exists(mediaDbPath))
            {
                File.Move(mediaDbPath, backupMediaDbPath);
            }

            if (isZip)
            {
                var missingMainEntry = false;
                await Task.Run(() =>
                {
                    using var zip = ZipFile.OpenRead(file.FullPath);
                    var mainEntry = zip.GetEntry(BasemixData.StandardDbName);
                    if (mainEntry == null)
                    {
                        missingMainEntry = true;
                        return;
                    }

                    mainEntry.ExtractToFile(this.DbPath);

                    var mediaEntry = zip.GetEntry(BasemixData.MediaDbName);
                    if (mediaEntry != null)
                    {
                        mediaEntry.ExtractToFile(mediaDbPath);
                    }
                });

                if (missingMainEntry)
                {
                    // Restore backups since the zip doesn't contain the expected database
                    File.Move(backupDbPath, this.DbPath);
                    if (File.Exists(backupMediaDbPath)) File.Move(backupMediaDbPath, mediaDbPath);
                    this.LastOperationSucceeded = false;
                    this.ErrorContext.LastError = $"The zip file does not contain '{BasemixData.StandardDbName}'. Please select a valid basemix backup.";
                    return;
                }
            }
            else
            {
                // Legacy single-file restore — only restores the main database
                await Task.Run(() =>
                {
                    using var loadedFile = File.Open(file.FullPath, FileMode.Open);
                    using var import = File.Open(this.DbPath, FileMode.CreateNew);
                    loadedFile.CopyTo(import);
                });
            }

            this.Migrator.Start();
            this.MediaMigrator.Start();
            this.DbModified = true;
            this.LastOperationSucceeded = true;
        }
        catch (Exception e)
        {
            this.LastOperationSucceeded = false;
            this.ErrorContext.LastError = $"Loading failed - you might need to manually fix this. Your old databases have been moved to {backupDbPath} and {backupMediaDbPath}, please make copies, then rename them to `db.sqlite` and `media.sqlite` to restore. Do not click load again, it will delete your backups. \nError Details Below:\n{e}";
        }
        finally
        {
            this.SyncError();
        }
    }

    private static async Task<bool> IsValidZipFile(string filePath)
    {
        try
        {
            // ZIP files begin with the magic bytes PK (0x50, 0x4B)
            var buffer = new byte[4];
            await using var fileStream = File.OpenRead(filePath);
            var bytesRead = await fileStream.ReadAsync(buffer, 0, 4);
            if (bytesRead < 4)
            {
                return false;
            }
            return buffer[0] == 0x50 && buffer[1] == 0x4B && buffer[2] == 0x03 && buffer[3] == 0x04;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> IsValidSqliteFile(string filePath)
    {
        try
        {
            // SQLite files begin with the magic header "SQLite format 3\0"
            const string sqliteMagicHeader = "SQLite format 3";
            var buffer = new byte[16];

            await using var fileStream = File.OpenRead(filePath);
            var bytesRead = await fileStream.ReadAsync(buffer, 0, 16);

            if (bytesRead < 16)
                return false;

            var header = System.Text.Encoding.UTF8.GetString(buffer, 0, sqliteMagicHeader.Length);
            return header == sqliteMagicHeader;
        }
        catch
        {
            return false;
        }
    }

    private void SyncError() => this.ErrorMessage = this.ErrorContext?.LastError;

    public void Dispose()
    {
        this.cts.Cancel();
        this.cts.Dispose();
    }
}
