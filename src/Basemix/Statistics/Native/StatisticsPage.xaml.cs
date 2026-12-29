using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Statistics.Native;

public partial class StatisticsPage : ContentPage
{
    private readonly NativePageHost<StatisticsViewModel> host;

    public StatisticsPage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<StatisticsViewModel>(this, PageLoadMode.Always);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }
}
