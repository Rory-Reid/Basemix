using Basemix.Services;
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
            builder.Services.AddBasemixViewModels();
            builder.Services.AddSingleton<IFileService, MauiFileService>();
            builder.Services.AddSingleton<IUserMessageService, MauiUserMessageService>();
            builder.Services.AddSingleton<IUiModeStore, MauiUiModeStore>();
            builder.Services.AddSingleton<INavigator, ShellNavigator>();
            builder.Services.AddSingleton<IPickerService, MauiPickerService>();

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
