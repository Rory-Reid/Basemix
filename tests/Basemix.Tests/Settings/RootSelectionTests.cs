using Basemix.Shared;
using Basemix.Tests.sdk;
using Shouldly;

namespace Basemix.Tests.Settings;

public class RootSelectionTests
{
    [Fact]
    public void Native_pending_launch_reverts_to_classic()
    {
        var store = new FakeUiModeStore { Mode = UiMode.Native };

        var result = RootSelection.Resolve(store, null, pendingNativeLaunch: true);

        result.Mode.ShouldBe(UiMode.Classic);
        result.RevertFromFailedNativeLaunch.ShouldBeTrue();
    }

    [Fact]
    public void Native_without_pending_launch_is_selected()
    {
        var store = new FakeUiModeStore { Mode = UiMode.Native };

        var result = RootSelection.Resolve(store, null, pendingNativeLaunch: false);

        result.Mode.ShouldBe(UiMode.Native);
        result.RevertFromFailedNativeLaunch.ShouldBeFalse();
    }

    [Fact]
    public void Env_override_wins_and_pending_launch_does_not_affect_classic()
    {
        var store = new FakeUiModeStore { Mode = UiMode.Classic };

        var result = RootSelection.Resolve(store, "native", pendingNativeLaunch: true);

        result.Mode.ShouldBe(UiMode.Classic);
        result.RevertFromFailedNativeLaunch.ShouldBeTrue();
    }
}
