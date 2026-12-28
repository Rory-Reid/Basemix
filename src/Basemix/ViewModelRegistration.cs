using Basemix.Db;
using Basemix.Import;
using Basemix.Lib;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Media.Persistence;
using Basemix.Lib.OwnerUpdates.Persistence;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Pedigrees.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Lib.Statistics.Persistence;
using Basemix.Litters;
using Basemix.Owners;
using Basemix.OwnerUpdates;
using Basemix.Rats;
using Basemix.Search;
using Basemix.Settings;
using Basemix.Shared;
using Basemix.Statistics;
using Basemix.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace Basemix;

public static class ViewModelRegistration
{
    public static IServiceCollection AddBasemixViewModels(this IServiceCollection services)
    {
        services.AddTransient<RatPickerViewModel>(sp => new RatPickerViewModel
        {
            Repository = sp.GetRequiredService<IRatsRepository>()
        });
        services.AddTransient<OwnerPickerViewModel>(sp => new OwnerPickerViewModel
        {
            Repository = sp.GetRequiredService<IOwnersRepository>()
        });
        services.AddTransient<RatsViewModel>(sp => new RatsViewModel
        {
            Repository = sp.GetRequiredService<IRatsRepository>(),
            Filter = sp.GetRequiredService<FilterContext>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<EditRatViewModel>(sp => new EditRatViewModel
        {
            Repository = sp.GetRequiredService<IRatsRepository>(),
            LittersRepository = sp.GetRequiredService<ILittersRepository>(),
            OwnersRepository = sp.GetRequiredService<IOwnersRepository>(),
            OptionsRepository = sp.GetRequiredService<IOptionsRepository>(),
            ProfileRepository = sp.GetRequiredService<IProfileRepository>(),
            MediaRepository = sp.GetRequiredService<IMediaRepository>(),
            PhotoPicker = sp.GetRequiredService<IPhotoPicker>(),
            ErrorContext = sp.GetRequiredService<ErrorContext>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<RatProfileViewModel>(sp => new RatProfileViewModel
        {
            Repository = sp.GetRequiredService<IRatsRepository>(),
            LittersRepository = sp.GetRequiredService<ILittersRepository>(),
            PedigreeRepository = sp.GetRequiredService<IPedigreeRepository>(),
            ProfileRepository = sp.GetRequiredService<IProfileRepository>(),
            MediaRepository = sp.GetRequiredService<IMediaRepository>(),
            SvgGenerator = sp.GetRequiredService<PedigreeSvgGenerator>(),
            DateSpanToString = sp.GetRequiredService<DateSpanToString>(),
            RatAgeToString = sp.GetRequiredService<RatAgeToString>(),
            NowDateOnly = sp.GetRequiredService<NowDateOnly>(),
            ErrorContext = sp.GetRequiredService<ErrorContext>(),
            HtmlPrinter = sp.GetRequiredService<IHtmlPrinter>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddSingleton<OwnerUpdatesDraftStore>();
        services.AddTransient<OwnerUpdatesViewModel>(sp => new OwnerUpdatesViewModel
        {
            DraftStore = sp.GetRequiredService<OwnerUpdatesDraftStore>(),
            UpdatesRepository = sp.GetRequiredService<IOwnerUpdatesRepository>()
        });
        services.AddTransient<LittersViewModel>(sp => new LittersViewModel
        {
            Repository = sp.GetRequiredService<ILittersRepository>(),
            Filter = sp.GetRequiredService<FilterContext>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<LitterProfileViewModel>(sp => new LitterProfileViewModel
        {
            Repository = sp.GetRequiredService<ILittersRepository>(),
            RatsRepository = sp.GetRequiredService<IRatsRepository>(),
            Estimator = sp.GetRequiredService<LitterEstimator>(),
            Now = sp.GetRequiredService<NowDateOnly>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<EditLitterViewModel>(sp => new EditLitterViewModel
        {
            Repository = sp.GetRequiredService<ILittersRepository>(),
            RatsRepository = sp.GetRequiredService<IRatsRepository>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<DeathReasonsViewModel>(sp => new DeathReasonsViewModel
        {
            Repository = sp.GetRequiredService<IOptionsRepository>()
        });
        services.AddTransient<StatisticsViewModel>(sp => new StatisticsViewModel
        {
            StatisticsRepository = sp.GetRequiredService<IStatisticsRepository>()
        });
        services.AddTransient<ToolsViewModel>(sp => new ToolsViewModel
        {
            GetDataDirectory = sp.GetRequiredService<GetDataDirectory>(),
            GetDatabasePath = sp.GetRequiredService<GetDatabasePath>(),
            Migrator = sp.GetRequiredService<Migrator>(),
            MediaMigrator = sp.GetRequiredService<MediaMigrator>(),
            ErrorContext = sp.GetRequiredService<ErrorContext>(),
            FileService = sp.GetRequiredService<IFileService>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<ImportRatRecordsViewModel>(sp => new ImportRatRecordsViewModel
        {
            LittersRepository = sp.GetRequiredService<ILittersRepository>(),
            RatsRepository = sp.GetRequiredService<IRatsRepository>(),
            OwnersRepository = sp.GetRequiredService<IOwnersRepository>(),
            FileService = sp.GetRequiredService<IFileService>()
        });
        services.AddTransient<OwnersViewModel>(sp => new OwnersViewModel
        {
            Repository = sp.GetRequiredService<IOwnersRepository>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<OwnerProfileViewModel>(sp => new OwnerProfileViewModel
        {
            Repository = sp.GetRequiredService<IOwnersRepository>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<EditOwnerViewModel>(sp => new EditOwnerViewModel
        {
            Repository = sp.GetRequiredService<IOwnersRepository>(),
            Nav = sp.GetRequiredService<INavigator>()
        });
        services.AddTransient<SettingsViewModel>(sp => new SettingsViewModel
        {
            Repository = sp.GetRequiredService<IProfileRepository>(),
            UiModeStore = sp.GetRequiredService<IUiModeStore>(),
            Nav = sp.GetRequiredService<INavigator>()
        });

        return services;
    }
}
