using Basemix.Services;

namespace Basemix.Shared.Native;

/// <summary>
/// Composition helper that owns the Shell-routed native page lifecycle contract. Pages keep their
/// ContentPage XAML root and delegate appearing/handler/error work to this host:
/// <list type="bullet">
/// <item>Resolves one VM per page instance (parameterless constructors still work for Shell registration).</item>
/// <item>Assigns <see cref="BindableObject.BindingContext"/> exactly once.</item>
/// <item>Runs initial loading off the UI thread with a re-entrancy/superseded guard.</item>
/// <item>Routes async event handlers through <see cref="RunSafeAsync"/> for a consistent error boundary.</item>
/// </list>
/// </summary>
public sealed class NativePageHost<TViewModel>
    where TViewModel : class, IInitializableViewModel
{
    private readonly Page page;
    private readonly PageLoadMode loadMode;
    private readonly Action<TViewModel>? configure;
    private readonly SemaphoreSlim loadGate = new(1, 1);
    private readonly AppearanceRefreshGuard refreshGuard = new();
    private readonly LoadGenerationTracker tracker;
    private TViewModel? viewModel;
    private ErrorContext? errorContext;
    private IUserMessageService? messages;
    private bool configured;

    public NativePageHost(Page page, PageLoadMode loadMode, Action<TViewModel>? configure = null)
    {
        this.page = page;
        this.loadMode = loadMode;
        this.configure = configure;
        this.tracker = new LoadGenerationTracker();
        this.page.Disappearing += (_, _) => this.tracker.Supersede();
    }

    /// <summary>
    /// Used by pushed/modal pages that already own a VM instance (for example pickers/export modals).
    /// The supplied VM is treated as already loaded; pair with <see cref="PageLoadMode.Once"/>.
    /// </summary>
    public NativePageHost(Page page, PageLoadMode loadMode, TViewModel existingViewModel,
        Action<TViewModel>? configure = null)
        : this(page, loadMode, configure)
    {
        this.viewModel = existingViewModel;
        this.tracker = new LoadGenerationTracker(initiallyLoaded: true);
    }

    public TViewModel ViewModel => this.viewModel ??= ServiceHelper.GetRequiredService<TViewModel>();

    public ErrorContext ErrorContext => this.errorContext ??= ServiceHelper.GetRequiredService<ErrorContext>();

    public IUserMessageService Messages => this.messages ??= ServiceHelper.GetRequiredService<IUserMessageService>();

    public TService GetService<TService>() where TService : notnull =>
        ServiceHelper.GetRequiredService<TService>();

    /// <summary>
    /// Suspends automatic appearance-driven refreshes until disposed. Native platforms can fire
    /// <c>OnAppearing</c> on the page beneath a full-screen modal (observed on Android/MacCatalyst)
    /// while the caller is still awaiting the modal/picker result. Without this guard the edit page
    /// would start a background reload before the caller applies the picker result, racing the
    /// mutation. Wrap the whole modal picker flow (await picker + apply result) in this scope; if
    /// an appearance event arrives after disposal it runs after the mutation has committed.
    /// </summary>
    public IDisposable SuspendAppearanceRefresh() => this.refreshGuard.Suspend();

    public async Task OnAppearingAsync()
    {
        await this.RunSafeAsync(this.HandleAppearingAsync);
    }

    private async Task HandleAppearingAsync()
    {
        var vm = this.viewModel ??= ServiceHelper.GetRequiredService<TViewModel>();
        if (!this.configured)
        {
            this.configure?.Invoke(vm);
            this.configured = true;
        }

        if (!ReferenceEquals(this.page.BindingContext, vm))
        {
            this.page.BindingContext = vm;
        }

        if (this.refreshGuard.IsSuspended)
        {
            return;
        }

        var action = this.tracker.GetAction(this.loadMode);
        if (action == PageLoadAction.None)
        {
            return;
        }

        await this.RunLoadAsync(vm, action);
    }

    private async Task RunLoadAsync(TViewModel vm, PageLoadAction action)
    {
        var token = this.tracker.BeginLoad();
        await this.loadGate.WaitAsync();
        try
        {
            // A newer appearance superseded a queued load while this one waited for the gate.
            if (!this.tracker.IsCurrent(token))
            {
                return;
            }

            if (action == PageLoadAction.Load)
            {
                await Task.Run(() => vm.InitializeAsync());
            }
            else if (action == PageLoadAction.RefreshPreservingDraft && vm is IDraftPreservingViewModel draftVm)
            {
                // Draft-preserving refreshes snapshot the live form, reload persisted data and merge
                // the draft back. Keep this on the UI thread so the snapshot cannot miss typing that
                // happens during a background load and notification handlers stay synchronously ordered.
                await draftVm.RefreshPreservingDraftAsync();
            }

            this.tracker.MarkLoaded(token);
        }
        finally
        {
            this.loadGate.Release();
        }
    }

    /// <summary>
    /// Error boundary for page lifecycle code and async event handlers. Exceptions are recorded
    /// in <see cref="ErrorContext.LastError"/> and presented as a blocking alert instead of
    /// escaping an async void handler.
    /// </summary>
    public async Task RunSafeAsync(Func<Task> action)
    {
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
