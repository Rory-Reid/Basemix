using Basemix.Import;
using Basemix.Lib.Owners;
using Basemix.Lib.Rats;
using Basemix.Litters;
using Basemix.Owners;
using Basemix.OwnerUpdates;
using Basemix.Rats;
using Basemix.Search;
using Basemix.Settings;
using Basemix.Shared;
using Basemix.Statistics;
using Basemix.Tests.sdk;
using Basemix.Tools;
using Microsoft.JSInterop;

namespace Basemix.Tests.Integration;

public class ViewModelRegistrationTests
{
    [Fact]
    public void View_models_build_and_resolve()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddLogging();
        serviceCollection.AddSingleton<IJSRuntime, NullJsRuntime>();
        serviceCollection.AddBasemix();
        serviceCollection.AddSingleton<INavigator, TestNavigationManager>();
        serviceCollection.AddSingleton<IUiModeStore, FakeUiModeStore>();
        serviceCollection.AddSingleton<IFileService, NullFileService>();
        serviceCollection.AddSingleton<IHtmlPrinter, NullHtmlPrinter>();
        serviceCollection.AddSingleton<IPhotoPicker, NullPhotoPicker>();
        serviceCollection.AddSingleton<IPickerService, NullPickerService>();
        serviceCollection.AddBasemixViewModels();

        var viewModelTypes = new[]
        {
            typeof(RatPickerViewModel),
            typeof(OwnerPickerViewModel),
            typeof(RatsViewModel),
            typeof(EditRatViewModel),
            typeof(RatProfileViewModel),
            typeof(OwnerUpdatesViewModel),
            typeof(LittersViewModel),
            typeof(LitterProfileViewModel),
            typeof(EditLitterViewModel),
            typeof(BulkAddOffspringViewModel),
            typeof(DeathReasonsViewModel),
            typeof(StatisticsViewModel),
            typeof(ToolsViewModel),
            typeof(ImportRatRecordsViewModel),
            typeof(OwnersViewModel),
            typeof(OwnerProfileViewModel),
            typeof(EditOwnerViewModel),
            typeof(SettingsViewModel)
        };

        foreach (var type in viewModelTypes)
        {
            var descriptor = Assert.Single(serviceCollection, descriptor => descriptor.ServiceType == type);
            Assert.Equal(ServiceLifetime.Transient, descriptor.Lifetime);
        }

        using var provider = serviceCollection.BuildServiceProvider(
            new ServiceProviderOptions {ValidateOnBuild = true, ValidateScopes = true});

        foreach (var type in viewModelTypes)
        {
            Assert.NotNull(provider.GetRequiredService(type));
        }
    }

    private sealed class NullFileService : IFileService
    {
        public string CacheDirectory => Path.GetTempPath();

        public Task<PickedFile?> PickBackupAsync() => Task.FromResult<PickedFile?>(null);

        public Task<PickedFile?> PickSpreadsheetAsync() => Task.FromResult<PickedFile?>(null);

        public Task SaveBackupAsync(string sourceFilePath, string fileName, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class NullHtmlPrinter : IHtmlPrinter
    {
        public Task PrintHtmlAsync(string html, string jobName) => Task.CompletedTask;
    }

    private sealed class NullPickerService : IPickerService
    {
        public Task<RatSearchResult?> PickRatAsync(RatPickerRequest request) =>
            Task.FromResult<RatSearchResult?>(null);

        public Task<OwnerSearchResult?> PickOwnerAsync(OwnerPickerRequest request) =>
            Task.FromResult<OwnerSearchResult?>(null);
    }
}
