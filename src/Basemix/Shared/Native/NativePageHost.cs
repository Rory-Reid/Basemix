using Basemix.Services;

namespace Basemix.Shared.Native;

/// <summary>
/// Composition helper that owns the Shell-routed native page lifecycle contract. Pages keep their
/// ContentPage XAML root and delegate appearing/handler/error work to this host:
/// <list type="bullet">
/// <item>Resolves one VM per page instance (parameterless constructors still work for Shell registration).</item>
/// <item>Assigns <see cref="BindableObject.BindingContext"/> exactly once.</item>
/// <item>Runs loading off the UI thread with a re-entrancy/superseded guard.</item>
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
    private TViewModel? viewModel;
    private ErrorContext? errorContext;
    private IUserMessageService? messages;
    private bool configured;
    private bool hasLoaded;
    private int loadGeneration;

    public NativePageHost(Page page, PageLoadMode loadMode, Action<TViewModel>? configure = null)
    {
        this.page = page;
        this.loadMode = loadMode;
        this.configure = configure;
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
        this.hasLoaded = true;
    }

    public TViewModel ViewModel => this.viewModel ??= ServiceHelper.GetRequiredService<TViewModel>();

    public ErrorContext ErrorContext => this.errorContext ??= ServiceHelper.GetRequiredService<ErrorContext>();

    public IUserMessageService Messages => this.messages ??= ServiceHelper.GetRequiredService<IUserMessageService>();

    public TService GetService<TService>() where TService : notnull =>
        ServiceHelper.GetRequiredService<TService>();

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

        var action = PageLifecyclePolicy.GetAction(this.loadMode, this.hasLoaded);
        if (action == PageLoadAction.None)
        {
            return;
        }

        await this.RunLoadAsync(vm, action);
        this.hasLoaded = true;
    }

    private async Task RunLoadAsync(TViewModel vm, PageLoadAction action)
    {
        var generation = Interlocked.Increment(ref this.loadGeneration);
        await this.loadGate.WaitAsync();
        try
        {
            // A newer appearance superseded a queued load while this one waited for the gate.
            if (generation != Volatile.Read(ref this.loadGeneration))
            {
                return;
            }

            if (action == PageLoadAction.Load)
            {
                await Task.Run(() => vm.InitializeAsync());
            }
            else if (action == PageLoadAction.RefreshPreservingDraft && vm is IDraftPreservingViewModel draftVm)
            {
                await Task.Run(() => draftVm.RefreshPreservingDraftAsync());
            }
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
            await MainThread.InvokeOnMainThreadAsync(() =>
                PageDialogs.ShowErrorAsync(
                    this.page,
                    "An unexpected error occurred. Details have been saved under Tools.",
                    "Something went wrong"));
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
