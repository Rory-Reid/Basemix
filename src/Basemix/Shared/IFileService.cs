namespace Basemix.Shared;

public record PickedFile(string FileName, string FullPath, Func<Task<Stream>>? OpenRead = null)
{
    public Task<Stream> OpenReadAsync() =>
        this.OpenRead != null ? this.OpenRead() : Task.FromResult<Stream>(File.OpenRead(this.FullPath));
}

public interface IFileService
{
    string CacheDirectory { get; }

    Task<PickedFile?> PickBackupAsync();
    Task<PickedFile?> PickSpreadsheetAsync();

    Task SaveBackupAsync(string sourceFilePath, string fileName, CancellationToken cancellationToken = default);
}
