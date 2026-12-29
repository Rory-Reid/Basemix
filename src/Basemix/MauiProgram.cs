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
                var field = handler.PlatformView;
                field.BackgroundColor = UIKit.UIColor.Clear;
                field.Layer.BorderWidth = 1;
                field.Layer.BorderColor = UIKit.UIColor.FromRGB(0xC7, 0xC7, 0xCC).CGColor;
                field.Layer.CornerRadius = 8;
                // MAUI positions the placeholder from lineFragmentPadding (ignoring the inset's
                // left edge) while typed text starts at inset.Left + padding. Keep horizontal
                // inset at zero and use lineFragmentPadding for both so placeholder, cursor and
                // text align, matching the Entry's 8pt left inset.
                field.TextContainerInset = new UIKit.UIEdgeInsets(8, 0, 8, 0);
                field.TextContainer.LineFragmentPadding = 8;
#if MACCATALYST
                // On Mac Catalyst taps below the current text line can miss the text
                // interaction's hit area. Add a non-cancelling tap recognizer that focuses the
                // editor and moves the caret to the end when the tap is in blank space below it.
                if (field.GestureRecognizers?.OfType<EditorFocusTapRecognizer>().Any() != true)
                {
                    field.AddGestureRecognizer(new EditorFocusTapRecognizer(field));
                }
#endif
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

#if MACCATALYST
        private sealed class EditorFocusTapRecognizer : UIKit.UITapGestureRecognizer
        {
            private readonly Microsoft.Maui.Platform.MauiTextView field;

            public EditorFocusTapRecognizer(Microsoft.Maui.Platform.MauiTextView field)
            {
                this.field = field;
                this.CancelsTouchesInView = false;
                this.ShouldRecognizeSimultaneously = (_, _) => true;
                this.AddTarget(this, new ObjCRuntime.Selector("OnTapped"));
            }

            [Foundation.Export("OnTapped")]
            private void OnTapped()
            {
                var point = this.LocationInView(this.field);
                var contentBottom = this.field.TextContainerInset.Top + this.field.ContentSize.Height;
                if (point.Y <= contentBottom)
                {
                    return;
                }

                if (!this.field.IsFirstResponder)
                {
                    this.field.BecomeFirstResponder();
                }

                if (this.field.Text is { } text)
                {
                    this.field.SelectedRange = new Foundation.NSRange(text.Length, 0);
                }
            }
        }
#endif
    }
}
