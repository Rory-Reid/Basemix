using Basemix.Lib.Rats;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Litters.Native;

[QueryProperty(nameof(LitterId), "id")]
public partial class LitterProfilePage : ContentPage
{
    private readonly NativePageHost<LitterProfileViewModel> host;

    public LitterProfilePage()
    {
        this.InitializeComponent();
        this.host = new NativePageHost<LitterProfileViewModel>(this, PageLoadMode.Always, viewModel =>
        {
            if (long.TryParse(this.LitterId, out var id))
            {
                viewModel.Id = id;
            }
        });
    }

    public string LitterId { get; set; } = string.Empty;

    private LitterProfileViewModel ViewModel => this.host.ViewModel;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.host.OnAppearingAsync();
    }

    private async void OnEditClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.ViewModel.Edit);

    private async void OnDamLabelTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => this.ViewModel is { LitterLoaded: true } vm && vm.Litter.DamId is { } damId
            ? vm.OpenRatProfile(damId.Value)
            : Task.CompletedTask);

    private async void OnSireLabelTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => this.ViewModel is { LitterLoaded: true } vm && vm.Litter.SireId is { } sireId
            ? vm.OpenRatProfile(sireId.Value)
            : Task.CompletedTask);

    private async void OnOffspringTapped(object? sender, TappedEventArgs e) =>
        await this.host.RunSafeAsync(() => e.Parameter is long ratId
            ? this.ViewModel.OpenRatProfile(ratId)
            : Task.CompletedTask);

    private async void OnAddDamClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.LitterLoaded)
            {
                await this.ViewModel.AddParent(Sex.Doe);
            }
        });

    private async void OnAddSireClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.LitterLoaded)
            {
                await this.ViewModel.AddParent(Sex.Buck);
            }
        });

    private async void OnFindDamClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.LitterLoaded)
            {
                return;
            }

            var result = await this.host.GetService<IPickerService>()
                .PickRatAsync(new RatPickerRequest("Find a dam", Sex.Doe));
            if (result != null)
            {
                await this.ViewModel.AssignDam(result);
                await this.ShowStatusAsync();
            }
        });

    private async void OnFindSireClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.LitterLoaded)
            {
                return;
            }

            var result = await this.host.GetService<IPickerService>()
                .PickRatAsync(new RatPickerRequest("Find a sire", Sex.Buck));
            if (result != null)
            {
                await this.ViewModel.AssignSire(result);
                await this.ShowStatusAsync();
            }
        });

    private async void OnAddOffspringClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (this.ViewModel.LitterLoaded)
            {
                await this.ViewModel.AddOffspring();
            }
        });

    private async void OnBulkAddOffspringClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.LitterLoaded)
            {
                return;
            }

            var page = new BulkAddOffspringPage(this.ViewModel.Id);
            await Shell.Current.Navigation.PushModalAsync(ModalNavigation.Create(page));
        });

    private async void OnFindOffspringClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(async () =>
        {
            if (!this.ViewModel.LitterLoaded)
            {
                return;
            }

            var result = await this.host.GetService<IPickerService>()
                .PickRatAsync(new RatPickerRequest("Find a rat", IsAssignedToLitter: false));
            if (result != null)
            {
                await this.ViewModel.AddExistingOffspring(result);
                await this.ShowStatusAsync();
            }
        });

    private async Task ShowStatusAsync()
    {
        if (!string.IsNullOrEmpty(this.ViewModel.StatusMessage))
        {
            await this.host.Messages.ShowSuccessAsync(this.ViewModel.StatusMessage);
        }
    }

    private async void OnMissingBackClicked(object? sender, EventArgs e) =>
        await this.host.RunSafeAsync(this.host.GoBackAsync);
}
