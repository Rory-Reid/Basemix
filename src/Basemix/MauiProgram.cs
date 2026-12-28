using Basemix.Db;
using Basemix.Import;
using Basemix.Lib;
using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Media.Persistence;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Pedigrees.Persistence;
using Basemix.Lib.OwnerUpdates.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Statistics.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Owners;
using Basemix.Litters;
using Basemix.OwnerUpdates;
using Basemix.Rats;
using Basemix.Search;
using Basemix.Services;
using Basemix.Settings;
using Basemix.Statistics;
using Basemix.Tools;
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
                .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("MaterialIcons-Regular.ttf", "MaterialIcons");
            })
                .UseMauiCommunityToolkit();

            builder.Services.AddMauiBlazorWebView();
#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
#endif
            builder.Services.AddBasemix();
            builder.Services.AddSingleton<IFileService, MauiFileService>();
            builder.Services.AddSingleton<IUserMessageService, MauiUserMessageService>();
            builder.Services.AddSingleton<IUiModeStore, MauiUiModeStore>();
            builder.Services.AddSingleton<INavigator, ShellNavigator>();
            builder.Services.AddSingleton<IPickerService, MauiPickerService>();
            builder.Services.AddTransient<RatPickerViewModel>(sp => new RatPickerViewModel
            {
                Repository = sp.GetRequiredService<IRatsRepository>()
            });
            builder.Services.AddTransient<OwnerPickerViewModel>(sp => new OwnerPickerViewModel
            {
                Repository = sp.GetRequiredService<IOwnersRepository>()
            });
            builder.Services.AddTransient<RatsViewModel>(sp => new RatsViewModel
            {
                Repository = sp.GetRequiredService<IRatsRepository>(),
                Filter = sp.GetRequiredService<FilterContext>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<EditRatViewModel>(sp => new EditRatViewModel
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
            builder.Services.AddTransient<RatProfileViewModel>(sp => new RatProfileViewModel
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
            builder.Services.AddTransient<OwnerUpdatesViewModel>(sp => new OwnerUpdatesViewModel
            {
                UpdatesRepository = sp.GetRequiredService<IOwnerUpdatesRepository>()
            });
            builder.Services.AddTransient<LittersViewModel>(sp => new LittersViewModel
            {
                Repository = sp.GetRequiredService<ILittersRepository>(),
                Filter = sp.GetRequiredService<FilterContext>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<LitterProfileViewModel>(sp => new LitterProfileViewModel
            {
                Repository = sp.GetRequiredService<ILittersRepository>(),
                RatsRepository = sp.GetRequiredService<IRatsRepository>(),
                Estimator = sp.GetRequiredService<LitterEstimator>(),
                Now = sp.GetRequiredService<NowDateOnly>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<EditLitterViewModel>(sp => new EditLitterViewModel
            {
                Repository = sp.GetRequiredService<ILittersRepository>(),
                RatsRepository = sp.GetRequiredService<IRatsRepository>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<DeathReasonsViewModel>(sp => new DeathReasonsViewModel
            {
                Repository = sp.GetRequiredService<IOptionsRepository>()
            });
            builder.Services.AddTransient<StatisticsViewModel>(sp => new StatisticsViewModel
            {
                StatisticsRepository = sp.GetRequiredService<IStatisticsRepository>()
            });
            builder.Services.AddTransient<ToolsViewModel>(sp => new ToolsViewModel
            {
                GetDataDirectory = sp.GetRequiredService<GetDataDirectory>(),
                GetDatabasePath = sp.GetRequiredService<GetDatabasePath>(),
                Migrator = sp.GetRequiredService<Migrator>(),
                MediaMigrator = sp.GetRequiredService<MediaMigrator>(),
                ErrorContext = sp.GetRequiredService<ErrorContext>(),
                FileService = sp.GetRequiredService<IFileService>(),
                Nav = sp.GetRequiredService<INavigator>()
            });
            builder.Services.AddTransient<ImportRatRecordsViewModel>(sp => new ImportRatRecordsViewModel
            {
                LittersRepository = sp.GetRequiredService<ILittersRepository>(),
                RatsRepository = sp.GetRequiredService<IRatsRepository>(),
                OwnersRepository = sp.GetRequiredService<IOwnersRepository>(),
                FileService = sp.GetRequiredService<IFileService>()
            });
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

            ConfigureNativeControlMappings();

            return builder.Build();
        }
    
        private static void ConfigureNativeControlMappings()
        {
#if IOS || MACCATALYST
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("BasemixFieldChrome", (handler, view) =>
            {
                var field = handler.PlatformView;
                field.BorderStyle = UIKit.UITextBorderStyle.None;
                field.BackgroundColor = UIKit.UIColor.Clear;
                if (view is Entry { ClassId: "Borderless" })
                {
                    return;
                }

                field.Layer.BorderWidth = 1;
                field.Layer.BorderColor = UIKit.UIColor.FromRGB(0xC7, 0xC7, 0xCC).CGColor;
                field.Layer.CornerRadius = 8;
                field.LeftView = new UIKit.UIView(new CoreGraphics.CGRect(0, 0, 8, 1));
                field.LeftViewMode = UIKit.UITextFieldViewMode.Always;
                field.RightView = new UIKit.UIView(new CoreGraphics.CGRect(0, 0, 8, 1));
                field.RightViewMode = UIKit.UITextFieldViewMode.Always;
            });

            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("BasemixFieldChrome", (handler, view) =>
            {
                if (handler.PlatformView is UIKit.UITextField field)
                {
                    field.BorderStyle = UIKit.UITextBorderStyle.None;
                    field.BackgroundColor = UIKit.UIColor.Clear;
                    field.Layer.BorderWidth = 1;
                    field.Layer.BorderColor = UIKit.UIColor.FromRGB(0xC7, 0xC7, 0xCC).CGColor;
                    field.Layer.CornerRadius = 8;
                    field.LeftView = new UIKit.UIView(new CoreGraphics.CGRect(0, 0, 8, 1));
                    field.LeftViewMode = UIKit.UITextFieldViewMode.Always;
                }
            });

            Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("BasemixFieldChrome", (handler, view) =>
            {
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.Layer.BorderWidth = 1;
                handler.PlatformView.Layer.BorderColor = UIKit.UIColor.FromRGB(0xC7, 0xC7, 0xCC).CGColor;
                handler.PlatformView.Layer.CornerRadius = 8;
                handler.PlatformView.TextContainerInset = new UIKit.UIEdgeInsets(8, 8, 8, 8);
            });

            Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("BasemixBorderless", (handler, view) =>
            {
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
                handler.PlatformView.Layer.BorderWidth = 0;
                foreach (var subview in handler.PlatformView.Subviews)
                {
                    subview.BackgroundColor = UIKit.UIColor.Clear;
                }
            });
#endif
        }
}
}
