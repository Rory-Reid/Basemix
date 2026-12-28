using Basemix.Shared;

namespace Basemix.Tests.sdk;

internal class FakeUiModeStore : IUiModeStore
{
    public UiMode Mode { get; set; } = UiMode.Classic;

    public UiMode Get() => this.Mode;

    public void Set(UiMode mode) => this.Mode = mode;
}
