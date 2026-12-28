using System.Reflection;
using Basemix.Shared;

namespace Basemix.Index;

public class IndexViewModel : ObservableViewModel, IInitializableViewModel
{
    public string Version { get; } = GetVersion();

    public string VersionText => $"Version {this.Version} (new interface)";

    public Task InitializeAsync() => Task.CompletedTask;

    private static string GetVersion()
    {
        var assembly = typeof(IndexViewModel).Assembly;
        var version = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "Unknown";

        var metadataIndex = version.IndexOf('+');
        if (metadataIndex >= 0)
        {
            version = version[..metadataIndex];
        }

        // Windows includes a fourth build part (e.g. 1.0.34.0) which isn't part of the display version.
        var parts = version.Split('.');
        if (parts.Length == 4 && parts[3] == "0")
        {
            version = string.Join('.', parts.Take(3));
        }

        return version;
    }
}
