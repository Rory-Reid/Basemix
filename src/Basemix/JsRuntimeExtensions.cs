using Microsoft.JSInterop;

namespace Basemix;

public static class JsRuntimeExtensions
{
    public static async Task GoBackAsync(this IJSRuntime runtime)
    {
        try
        {
            await runtime.InvokeVoidAsync("history.back");
        }
        catch (Exception)
        {
            // Browser history isn't available in every hosting context (for example prerendering or a disconnected circuit).
        }
    }
}
