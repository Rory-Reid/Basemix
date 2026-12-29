using Basemix.Db;
using Basemix.Native;
using Basemix.Shared;

namespace Basemix
{
    public partial class App : Application
    {
        private const string NativeLaunchPendingKey = "native_launch_pending";

        private readonly Migrator migrator;
        private readonly MediaMigrator mediaMigrator;
        private readonly IUiModeStore uiModeStore;
        private readonly ErrorContext errorContext;
        private UiMode activeMode = UiMode.Classic;

        public App(Migrator migrator, MediaMigrator mediaMigrator, IUiModeStore uiModeStore, ErrorContext errorContext)
        {
            this.InitializeComponent();
            this.UserAppTheme = AppTheme.Light;
            this.migrator = migrator;
            this.mediaMigrator = mediaMigrator;
            this.uiModeStore = uiModeStore;
            this.errorContext = errorContext;
            AppDomain.CurrentDomain.UnhandledException += this.OnUnhandledException;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            this.migrator.Start();
            this.mediaMigrator.Start();

            var overrideMode = Environment.GetEnvironmentVariable(UiModeResolver.OverrideEnvVar);
            var pendingNative = Preferences.Default.Get(NativeLaunchPendingKey, false);
            var selection = RootSelection.Resolve(this.uiModeStore, overrideMode, pendingNative);
            var mode = selection.Mode;

            if (selection.RevertFromFailedNativeLaunch)
            {
                // The previous native launch didn't finish starting; revert so the app remains usable.
                this.FallbackToClassic("The new interface failed to start, so Basemix reverted to the classic interface.");
            }

            Page root;
            if (mode == UiMode.Native)
            {
                try
                {
                    Preferences.Default.Set(NativeLaunchPendingKey, true);
                    root = new AppShell(this.errorContext);
                }
                catch (Exception e)
                {
                    Preferences.Default.Set(NativeLaunchPendingKey, false);
                    this.uiModeStore.Set(UiMode.Classic);
                    this.FallbackToClassic($"The new interface failed to start:\n{e}");
                    root = new MainPage();
                    mode = UiMode.Classic;
                }
            }
            else
            {
                root = new MainPage();
            }

            var window = new Window(root)
            {
                StatusBarTheme = StatusBarTheme.Dark
            };
            this.activeMode = mode;

            return window;
        }

        private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
        {
            if (this.activeMode != UiMode.Native)
            {
                return;
            }

            this.FallbackToClassic(
                $"The new interface failed unexpectedly. Basemix will use the classic interface on the next launch:\n{e.ExceptionObject}");
        }

        private void FallbackToClassic(string message)
        {
            this.errorContext.LastError = message;
            this.uiModeStore.Set(UiMode.Classic);
            Preferences.Default.Set(NativeLaunchPendingKey, false);
        }
    }
}
