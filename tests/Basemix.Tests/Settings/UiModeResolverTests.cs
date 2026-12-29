using Basemix.Shared;
using Basemix.Tests.sdk;
using Shouldly;

namespace Basemix.Tests.Settings;

public class UiModeResolverTests
{
    [Fact]
    public void Uses_store_value_when_no_override()
    {
        var store = new FakeUiModeStore { Mode = UiMode.Native };

        UiModeResolver.Resolve(store).ShouldBe(UiMode.Native);
    }

    [Theory]
    [InlineData("native", UiMode.Native)]
    [InlineData("NATIVE", UiMode.Native)]
    [InlineData(" classic ", UiMode.Classic)]
    public void Override_takes_precedence(string value, UiMode expected)
    {
        var store = new FakeUiModeStore { Mode = expected == UiMode.Native ? UiMode.Classic : UiMode.Native };

        UiModeResolver.Resolve(store, value).ShouldBe(expected);
    }

    [Fact]
    public void Unrecognised_override_falls_back_to_store()
    {
        var store = new FakeUiModeStore { Mode = UiMode.Native };

        UiModeResolver.Resolve(store, "nonsense").ShouldBe(UiMode.Native);
    }
}
