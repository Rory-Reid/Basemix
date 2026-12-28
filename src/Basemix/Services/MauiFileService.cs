using Basemix.Shared;
using CommunityToolkit.Maui.Storage;

namespace Basemix.Services;

/// <summary>
/// MAUI Essentials file picking, saving and sharing used by the Tools and Import flows.
/// </summary>
public class MauiFileService : IFileService
{
    public string CacheDirectory => FileSystem.Current.CacheDirectory;

    public async Task<PickedFile?> PickBackupAsync()
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Select a backup file (basemix-backup.zip or basemix.sqlite3)",
            FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] {"public.data"}}, // Allow all files - iOS doesn't have predefined SQLite UTTypes
                { DevicePlatform.Android, new[] {"application/vnd.sqlite3", "application/x-sqlite3", "application/octet-stream", "application/zip"}}, // MIME type
                { DevicePlatform.WinUI, new[] {".sqlite3", ".sqlite", ".zip"}}, // file extension
                { DevicePlatform.macOS, new[] {"sqlite3", "sqlite", "zip"}}, // UTType values
                { DevicePlatform.MacCatalyst, new[] {"sqlite3", "sqlite", "public.zip-archive"}}
            })
        });

        return file == null ? null : new PickedFile(file.FileName, file.FullPath, () => file.OpenReadAsync());
    }

    public async Task<PickedFile?> PickSpreadsheetAsync()
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] { "com.microsoft.excel.xls", "org.openxmlformats.spreadsheetml.sheet" } }, // UTType values
                { DevicePlatform.Android, new[] { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" } }, // MIME type
                { DevicePlatform.WinUI, new[] { ".xlsx" } }, // file extension
                { DevicePlatform.macOS, new[] { "xlsx" } }, // UTType values
                { DevicePlatform.MacCatalyst, new[] { "xlsx" } }, // UTType values
            })
        });

        return file == null ? null : new PickedFile(file.FileName, file.FullPath, () => file.OpenReadAsync());
    }

    public async Task SaveBackupAsync(string sourceFilePath, string fileName, CancellationToken cancellationToken = default)
    {
#if ANDROID
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Save database backup",
            File = new ShareFile(sourceFilePath)
        });
#else
        await using var file = new FileStream(sourceFilePath, FileMode.Open);
        try
        {
            await FileSaver.Default.SaveAsync(fileName, file, cancellationToken);
        }
        catch (FolderPickerException e) when (e.Message is "Operation cancelled.")
        {
        }
        catch (FileSaveException e) when (e.Message is "Path doesn't exist.")
        {
            // CommunityToolkit doesn't handle people "cancelling" the file dialog and instead throws this exception.
        }
        catch (IndexOutOfRangeException e) when (e.Message.Contains("Arg_IndexOutOfRangeException"))
        {
            // Potential bug in CommunityToolkit for android. Seems to be an issue with returning the filepath
            // and not with actually saving the file. I can safely ignore it for now.
        }
#endif
    }
}
