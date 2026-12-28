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

        public App(Migrator migrator, MediaMigrator mediaMigrator, IUiModeStore uiModeStore, ErrorContext errorContext)
        {
            this.InitializeComponent();
            this.migrator = migrator;
            this.mediaMigrator = mediaMigrator;
            this.uiModeStore = uiModeStore;
            this.errorContext = errorContext;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            this.migrator.Start();
            this.mediaMigrator.Start();

            var overrideMode = Environment.GetEnvironmentVariable(UiModeResolver.OverrideEnvVar);
            var mode = UiModeResolver.Resolve(this.uiModeStore, overrideMode);

            if (mode == UiMode.Native && Preferences.Default.Get(NativeLaunchPendingKey, false))
            {
                // The previous native launch didn't finish starting; revert so the app remains usable.
                this.FallbackToClassic("The new interface failed to start, so Basemix reverted to the classic interface.");
                mode = UiMode.Classic;
            }

            Page root;
            if (mode == UiMode.Native)
            {
                try
                {
                    Preferences.Default.Set(NativeLaunchPendingKey, true);
                    root = new AppShell();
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

            if (mode == UiMode.Native)
            {
                window.Created += (_, _) => Preferences.Default.Set(NativeLaunchPendingKey, false);
            }

            return window;
        }

        private void FallbackToClassic(string message)
        {
            this.errorContext.LastError = message;
            this.uiModeStore.Set(UiMode.Classic);
            Preferences.Default.Set(NativeLaunchPendingKey, false);
        }
    }
}
