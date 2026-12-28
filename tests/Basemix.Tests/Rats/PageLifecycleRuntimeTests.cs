using Basemix.Shared;
using Shouldly;

namespace Basemix.Tests.Rats;

public class PageLifecycleRuntimeTests
{
    [Fact]
    public void Refresh_guard_tracks_nested_suspensions_and_is_idempotent_on_dispose()
    {
        var guard = new AppearanceRefreshGuard();
        guard.IsSuspended.ShouldBeFalse();

        var outer = guard.Suspend();
        var inner = guard.Suspend();
        guard.IsSuspended.ShouldBeTrue();

        inner.Dispose();
        guard.IsSuspended.ShouldBeTrue();
        inner.Dispose(); // idempotent

        outer.Dispose();
        guard.IsSuspended.ShouldBeFalse();
    }

    [Fact]
    public void Superseded_load_does_not_mark_page_loaded()
    {
        var tracker = new LoadGenerationTracker();
        var staleToken = tracker.BeginLoad();
        tracker.Supersede();
        tracker.MarkLoaded(staleToken);

        tracker.HasLoaded.ShouldBeFalse();
        tracker.GetAction(PageLoadMode.Once).ShouldBe(PageLoadAction.Load);
    }

    [Fact]
    public void Failed_load_does_not_mark_page_loaded_and_retries()
    {
        var tracker = new LoadGenerationTracker();
        _ = tracker.BeginLoad(); // load throws before MarkLoaded

        tracker.HasLoaded.ShouldBeFalse();
        tracker.GetAction(PageLoadMode.Once).ShouldBe(PageLoadAction.Load);
    }

    [Fact]
    public void Successful_current_load_marks_page_loaded()
    {
        var tracker = new LoadGenerationTracker();
        var token = tracker.BeginLoad();
        tracker.MarkLoaded(token);

        tracker.HasLoaded.ShouldBeTrue();
        tracker.GetAction(PageLoadMode.Once).ShouldBe(PageLoadAction.None);
        tracker.GetAction(PageLoadMode.Always).ShouldBe(PageLoadAction.Load);
        tracker.GetAction(PageLoadMode.OnReturnFromChild).ShouldBe(PageLoadAction.RefreshPreservingDraft);
    }

    [Fact]
    public void Newer_load_wins_when_two_appearances_overlap()
    {
        var tracker = new LoadGenerationTracker();
        var first = tracker.BeginLoad();
        var second = tracker.BeginLoad();

        tracker.IsCurrent(first).ShouldBeFalse();
        tracker.IsCurrent(second).ShouldBeTrue();
        tracker.MarkLoaded(first);
        tracker.HasLoaded.ShouldBeFalse();
        tracker.MarkLoaded(second);
        tracker.HasLoaded.ShouldBeTrue();
    }
}
