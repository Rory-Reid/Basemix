namespace Basemix.Shared;

public record PickedFile(string FileName, string FullPath);

public interface IFileService
{
    string CacheDirectory { get; }

    Task<PickedFile?> PickBackupAsync();
    Task<PickedFile?> PickSpreadsheetAsync();

    Task SaveBackupAsync(string sourceFilePath, string fileName, CancellationToken cancellationToken = default);
}
