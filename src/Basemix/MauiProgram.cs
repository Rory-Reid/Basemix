using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Owners;
using Basemix.Services;
using Basemix.Settings;
using Basemix.Shared;
using CommunityToolkit.Maui;
using Microsoft.Extensions.DependencyInjection;

namespace Basemix
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts => { fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"); })
                .UseMauiCommunityToolkit();

            builder.Services.AddMauiBlazorWebView();
#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
#endif
            builder.Services.AddBasemix();
            builder.Services.AddSingleton<IFileService, MauiFileService>();
            builder.Services.AddSingleton<IUiModeStore, MauiUiModeStore>();
            builder.Services.AddSingleton<INavigator, ShellNavigator>();
            builder.Services.AddTransient<OwnersViewModel>(sp => new OwnersViewModel
            {
                Repository = sp.GetRequiredService<IOwnersRepository>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<OwnerProfileViewModel>(sp => new OwnerProfileViewModel
            {
                Repository = sp.GetRequiredService<IOwnersRepository>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<EditOwnerViewModel>(sp => new EditOwnerViewModel
            {
                Repository = sp.GetRequiredService<IOwnersRepository>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<SettingsViewModel>(sp => new SettingsViewModel
            {
                Repository = sp.GetRequiredService<IProfileRepository>(),
                UiModeStore = sp.GetRequiredService<IUiModeStore>(),
                Nav = sp.GetRequiredService<INavigator>()
            });

            return builder.Build();
        }
    }
}
