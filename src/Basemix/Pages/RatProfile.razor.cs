using Basemix.Lib;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Media.Persistence;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Pedigrees.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Settings.Persistence;
using Basemix.Rats;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Basemix.Pages;

public partial class RatProfile
{
    [Inject] public IRatsRepository Repository { get; set; } = null!;
    [Inject] public ILittersRepository LittersRepository { get; set; } = null!;
    [Inject] public IPedigreeRepository PedigreeRepository { get; set; } = null!;
    [Inject] public IProfileRepository ProfileRepository { get; set; } = null!;
    [Inject] public NavigationManager Nav { get; set; } = null!;
    [Inject] public IJSRuntime JsRuntime { get; set; } = null!;
    [Inject] public PedigreeSvgGenerator SvgGenerator { get; set; } = null!;
    [Inject] public DateSpanToString DateSpanToString { get; set; } = null!;
    [Inject] public RatAgeToString RatAgeToString { get; set; } = null!;
    [Inject] public NowDateOnly NowDateOnly { get; set; } = null!;
    [Inject] public ErrorContext ErrorContext { get; set; } = null!;
    [Inject] public IHtmlPrinter HtmlPrinter { get; set; } = null!;
    [Inject] public IMediaRepository MediaRepository { get; set; } = null!;

    [Parameter] public long Id { get; set; }

    public RatProfileViewModel Vm { get; private set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        this.Vm = new RatProfileViewModel
        {
            Id = this.Id,
            Repository = this.Repository,
            LittersRepository = this.LittersRepository,
            PedigreeRepository = this.PedigreeRepository,
            ProfileRepository = this.ProfileRepository,
            MediaRepository = this.MediaRepository,
            SvgGenerator = this.SvgGenerator,
            DateSpanToString = this.DateSpanToString,
            RatAgeToString = this.RatAgeToString,
            NowDateOnly = this.NowDateOnly,
            ErrorContext = this.ErrorContext,
            HtmlPrinter = this.HtmlPrinter,
            Nav = new BlazorNavigator(this.Nav, this.JsRuntime)
        };
        await this.Vm.InitializeAsync();
    }
}
