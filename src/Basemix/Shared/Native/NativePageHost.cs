using Basemix.Services;

namespace Basemix.Shared.Native;

/// <summary>
/// Owns the Shell-routed native page lifecycle: one view model per page, appearance-driven loading,
/// a non-queueing interaction gate, and a common error boundary for async event handlers.
/// </summary>
public sealed class NativePageHost<TViewModel>
    where TViewModel : PageViewModel, IInitializableViewModel
{
    private readonly Page page;
    private readonly PageLoadMode loadMode;
    private readonly Action<TViewModel>? configure;
    private TViewModel? viewModel;
    private ErrorContext? errorContext;
    private IUserMessageService? messages;
    private bool configured;
    private bool hasLoaded;
    private bool operationInProgress;

    public NativePageHost(Page page, PageLoadMode loadMode, Action<TViewModel>? configure = null)
    {
        this.page = page;
        this.loadMode = loadMode;
        this.configure = configure;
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

    public async Task OnAppearingAsync() => await this.RunSafeAsync(this.HandleAppearingAsync);

    private async Task HandleAppearingAsync()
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
                await Task.Run(() => vm.InitializeAsync());
            }
            else if (action == PageLoadAction.RefreshPreservingDraft && vm is IDraftPreservingViewModel draftVm)
            {
                await draftVm.RefreshPreservingDraftAsync();
            }
        });
        this.hasLoaded = true;
    }

    /// <summary>
    /// Runs one page operation at a time. Repeated input and appearance events arriving during an
    /// operation are ignored, keeping mutations, navigation, and picker result application serialized.
    /// </summary>
    public async Task RunSafeAsync(Func<Task> action)
    {
        if (this.operationInProgress)
        {
            return;
        }

        this.operationInProgress = true;
        try
        {
            await action();
        }
        catch (Exception e)
        {
            this.ErrorContext.LastError = e.ToString();
            try
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                    PageDialogs.ShowErrorAsync(
                        this.page,
                        "An unexpected error occurred. Details have been saved under Tools.",
                        "Something went wrong"));
            }
            catch
            {
                // The page may already be disappearing; never let alert presentation escape.
            }
        }
        finally
        {
            this.operationInProgress = false;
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
