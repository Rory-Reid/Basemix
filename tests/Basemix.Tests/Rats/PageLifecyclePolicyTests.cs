using Basemix.Shared;
using Shouldly;

namespace Basemix.Tests.Rats;

public class PageLifecyclePolicyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Always_loads_on_every_appearance(bool hasLoaded) =>
        PageLifecyclePolicy.GetAction(PageLoadMode.Always, hasLoaded)
            .ShouldBe(PageLoadAction.Load);

    [Fact]
    public void Once_loads_on_first_appearance_only()
    {
        PageLifecyclePolicy.GetAction(PageLoadMode.Once, false)
            .ShouldBe(PageLoadAction.Load);
        PageLifecyclePolicy.GetAction(PageLoadMode.Once, true)
            .ShouldBe(PageLoadAction.None);
    }

    [Fact]
    public void On_return_from_child_loads_first_then_refreshes_preserving_draft()
    {
        PageLifecyclePolicy.GetAction(PageLoadMode.OnReturnFromChild, false)
            .ShouldBe(PageLoadAction.Load);
        PageLifecyclePolicy.GetAction(PageLoadMode.OnReturnFromChild, true)
            .ShouldBe(PageLoadAction.RefreshPreservingDraft);
    }
}
