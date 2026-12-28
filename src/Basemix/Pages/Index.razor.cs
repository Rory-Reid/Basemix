using Basemix.Index;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class Index
{
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;

    public IndexViewModel Vm { get; } = new();
}
