using Basemix.Services;

namespace Basemix.Shared.Native;

/// <summary>
/// Owns the native page's view model, appearance-driven loading and error reporting.
/// </summary>
public sealed class NativePageHost<TViewModel>
    where TViewModel : PageViewModel, IInitializableViewModel
{
    private readonly Page page;
    private readonly PageLoadMode loadMode;
    private readonly Action<TViewModel>? configure;
    private readonly NativePageOperations operations;
    private TViewModel? viewModel;
    private ErrorContext? errorContext;
    private IUserMessageService? messages;
    private bool configured;
    private bool hasLoaded;
    private bool disappeared;

    public NativePageHost(Page page, PageLoadMode loadMode, Action<TViewModel>? configure = null)
    {
        this.page = page;
        this.loadMode = loadMode;
        this.configure = configure;
        this.operations = new NativePageOperations(this.ReportErrorAsync);
        page.Appearing += (_, _) => this.disappeared = false;
        page.Disappearing += (_, _) => this.disappeared = true;
    }

    /// <summary>
    /// Used by pushed/modal pages that already own a loaded VM instance (for example pickers/export modals).
    /// Pair with <see cref="PageLoadMode.Once"/>.
    /// </summary>
    public NativePageHost(Page page, PageLoadMode loadMode, TViewModel existingViewModel,
        Action<TViewModel>? configure = null)
        : this(page, loadMode, configure)
    {
        this.viewModel = existingViewModel;
        this.hasLoaded = true;
        existingViewModel.MarkLoadCompleted();
    }

    public TViewModel ViewModel => this.viewModel ??= ServiceHelper.GetRequiredService<TViewModel>();

    public ErrorContext ErrorContext => this.errorContext ??= ServiceHelper.GetRequiredService<ErrorContext>();

    public IUserMessageService Messages => this.messages ??= ServiceHelper.GetRequiredService<IUserMessageService>();

    public TService GetService<TService>() where TService : notnull =>
        ServiceHelper.GetRequiredService<TService>();

    public Task OnAppearingAsync(bool initializeOnUiThread = false) =>
        this.RunSafeAsync(() => this.HandleAppearingAsync(initializeOnUiThread));

    // List input and page appearances request the same reload of the current search and filters.
    public Task ReloadListAsync() =>
        this.RequestRefreshAsync(() => this.HandleAppearingAsync(initializeOnUiThread: true));

    public Task RequestRefreshAsync(Func<Task> refresh) => this.operations.RequestRefreshAsync(refresh);

    private async Task HandleAppearingAsync(bool initializeOnUiThread)
    {
        var vm = this.ViewModel;
        if (!this.configured)
        {
            this.configure?.Invoke(vm);
            this.configured = true;
        }

        if (!ReferenceEquals(this.page.BindingContext, vm))
        {
            this.page.BindingContext = vm;
        }

        var action = PageLifecyclePolicy.GetAction(this.loadMode, this.hasLoaded);
        if (action == PageLoadAction.None)
        {
            return;
        }

        await vm.RunLoadAsync(async () =>
        {
            if (action == PageLoadAction.Load)
            {
                if (initializeOnUiThread)
                {
                    await vm.InitializeAsync();
                }
                else
                {
                    await Task.Run(() => vm.InitializeAsync());
                }
            }
            else if (action == PageLoadAction.RefreshPreservingDraft && vm is IDraftPreservingViewModel draftVm)
            {
                await draftVm.RefreshPreservingDraftAsync();
            }
        });
        this.hasLoaded = true;
    }

    public Task RunSafeAsync(Func<Task> action) => this.operations.RunExclusiveAsync(action);

    private async Task ReportErrorAsync(Exception error)
    {
        this.ErrorContext.LastError = error.ToString();
        if (this.disappeared)
        {
            return;
        }

        try
        {
            await PageDialogs.ShowErrorAsync(
                this.page,
                "An unexpected error occurred. Details have been saved under Tools.",
                "Something went wrong");
        }
        catch
        {
            // The page can disappear while the alert is being presented.
        }
    }

    public Task GoBackAsync()
    {
        if (Shell.Current is { Navigation.NavigationStack.Count: > 1 } shell)
        {
            return shell.GoToAsync("..");
        }

        return Task.CompletedTask;
    }
}
