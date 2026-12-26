using Microsoft.JSInterop;

namespace Basemix;

public class JsInteropExports
{
    private readonly IJSRuntime runtime;

    public JsInteropExports(IJSRuntime runtime)
    {
        this.runtime = runtime;
    }

    public Task HistoryBack() =>
        this.runtime.GoBackAsync();
}

public delegate Task HistoryBack();