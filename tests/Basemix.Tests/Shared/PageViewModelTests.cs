using Basemix.Shared;
using Shouldly;

namespace Basemix.Tests.Shared;

public class PageViewModelTests
{
    [Fact]
    public void Initial_state_is_interactive_without_a_completed_load()
    {
        var viewModel = new TestPageViewModel();

        viewModel.IsLoading.ShouldBeFalse();
        viewModel.HasCompletedLoad.ShouldBeFalse();
        viewModel.IsInteractionEnabled.ShouldBeTrue();
        viewModel.ShowContent.ShouldBeFalse();
        viewModel.ShowNotFound.ShouldBeFalse();
    }

    [Fact]
    public async Task Successful_load_exposes_loading_and_completion_states()
    {
        var viewModel = new TestPageViewModel { Found = true };
        var loadStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishLoad = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var load = viewModel.RunLoadAsync(async () =>
        {
            loadStarted.SetResult();
            await finishLoad.Task;
        });
        await loadStarted.Task;

        viewModel.IsLoading.ShouldBeTrue();
        viewModel.IsInteractionEnabled.ShouldBeFalse();
        viewModel.HasCompletedLoad.ShouldBeFalse();
        viewModel.ShowContent.ShouldBeFalse();
        viewModel.ShowNotFound.ShouldBeFalse();

        finishLoad.SetResult();
        await load;

        viewModel.IsLoading.ShouldBeFalse();
        viewModel.IsInteractionEnabled.ShouldBeTrue();
        viewModel.HasCompletedLoad.ShouldBeTrue();
        viewModel.ShowContent.ShouldBeTrue();
        viewModel.ShowNotFound.ShouldBeFalse();
    }

    [Fact]
    public async Task Missing_record_is_visible_only_after_loading_finishes()
    {
        var viewModel = new TestPageViewModel();
        var finishLoad = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var load = viewModel.RunLoadAsync(() => finishLoad.Task);
        viewModel.ShowNotFound.ShouldBeFalse();

        finishLoad.SetResult();
        await load;

        viewModel.HasCompletedLoad.ShouldBeTrue();
        viewModel.ShowNotFound.ShouldBeTrue();
    }

    [Fact]
    public async Task Failed_initial_load_resets_loading_without_completing_the_load()
    {
        var viewModel = new TestPageViewModel();

        await Should.ThrowAsync<InvalidOperationException>(() => viewModel.RunLoadAsync(
            () => Task.FromException(new InvalidOperationException("Load failed"))));

        viewModel.IsLoading.ShouldBeFalse();
        viewModel.IsInteractionEnabled.ShouldBeTrue();
        viewModel.HasCompletedLoad.ShouldBeFalse();
        viewModel.ShowContent.ShouldBeFalse();
        viewModel.ShowNotFound.ShouldBeFalse();
    }

    private sealed class TestPageViewModel : PageViewModel
    {
        public bool Found { get; init; }
        public bool ShowContent => this.HasCompletedLoad && !this.IsLoading && this.Found;
        public bool ShowNotFound => this.HasCompletedLoad && !this.IsLoading && !this.Found;

        protected override void OnPageLoadStateChanged()
        {
            this.OnPropertyChanged(nameof(this.ShowContent));
            this.OnPropertyChanged(nameof(this.ShowNotFound));
        }
    }
}
