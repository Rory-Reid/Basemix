using Basemix.Import;
using Basemix.Litters;
using Basemix.Owners;
using Basemix.OwnerUpdates;
using Basemix.Rats;
using Basemix.Search;
using Basemix.Settings;
using Basemix.Statistics;
using Basemix.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace Basemix;

public static class ViewModelRegistration
{
    public static IServiceCollection AddBasemixViewModels(this IServiceCollection services)
    {
        services.AddTransient<RatPickerViewModel>();
        services.AddTransient<OwnerPickerViewModel>();
        services.AddTransient<RatsViewModel>();
        services.AddTransient<EditRatViewModel>();
        services.AddTransient<RatProfileViewModel>();
        services.AddSingleton<OwnerUpdatesDraftStore>();
        services.AddTransient<OwnerUpdatesViewModel>();
        services.AddTransient<LittersViewModel>();
        services.AddTransient<LitterProfileViewModel>();
        services.AddTransient<EditLitterViewModel>();
        services.AddTransient<BulkAddOffspringViewModel>();
        services.AddTransient<DeathReasonsViewModel>();
        services.AddTransient<StatisticsViewModel>();
        services.AddTransient<ToolsViewModel>();
        services.AddTransient<ImportRatRecordsViewModel>();
        services.AddTransient<OwnersViewModel>();
        services.AddTransient<OwnerProfileViewModel>();
        services.AddTransient<EditOwnerViewModel>();
        services.AddTransient<SettingsViewModel>();

        return services;
    }
}
