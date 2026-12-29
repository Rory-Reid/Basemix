namespace Basemix.Shared;

public abstract class PageViewModel : ObservableViewModel
{
    private bool isLoading;
    private bool hasCompletedLoad;

    public bool IsLoading
    {
        get => this.isLoading;
        private set
        {
            if (this.SetProperty(ref this.isLoading, value))
            {
                this.OnPropertyChanged(nameof(this.IsInteractionEnabled));
                this.OnPageLoadStateChanged();
            }
        }
    }

    public bool HasCompletedLoad
    {
        get => this.hasCompletedLoad;
        private set
        {
            if (this.SetProperty(ref this.hasCompletedLoad, value))
            {
                this.OnPageLoadStateChanged();
            }
        }
    }

    public bool IsInteractionEnabled => !this.IsLoading;

    public async Task RunLoadAsync(Func<Task> load)
    {
        this.IsLoading = true;
        try
        {
            await load();
            this.HasCompletedLoad = true;
        }
        finally
        {
            this.IsLoading = false;
        }
    }

    internal void MarkLoadCompleted() => this.HasCompletedLoad = true;

    protected virtual void OnPageLoadStateChanged()
    {
    }
}
