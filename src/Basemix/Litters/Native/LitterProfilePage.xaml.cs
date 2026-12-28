using Basemix.Lib.Rats;
using Basemix.Services;
using Basemix.Shared;

namespace Basemix.Litters.Native;

[QueryProperty(nameof(LitterId), "id")]
public partial class LitterProfilePage : ContentPage
{
    private LitterProfileViewModel? viewModel;

    public LitterProfilePage()
    {
        this.InitializeComponent();
    }

    public string LitterId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        this.viewModel = ServiceHelper.GetRequiredService<LitterProfileViewModel>();
        if (long.TryParse(this.LitterId, out var id))
        {
            this.viewModel.Id = id;
        }

        await this.viewModel.InitializeAsync();

        this.Missing.IsVisible = !this.viewModel.LitterLoaded;
        this.Body.IsVisible = this.viewModel.LitterLoaded;
        if (!this.viewModel.LitterLoaded)
        {
            return;
        }

        this.BindingContext = this.viewModel;
        this.Refresh();
    }

    private void Refresh()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var vm = this.viewModel;
        var litter = vm.Litter;
        this.LitterNameLabel.Text = vm.LitterName();

        this.DamLabel.Text = vm.HasDam ? litter.DamName ?? "Unnamed Dam" : string.Empty;
        this.DamLabel.IsVisible = vm.HasDam;
        this.DamActions.IsVisible = !vm.HasDam;

        this.SireLabel.Text = vm.HasSire ? litter.SireName ?? "Unnamed Sire" : string.Empty;
        this.SireLabel.IsVisible = vm.HasSire;
        this.SireActions.IsVisible = !vm.HasSire;

        this.PairingLabel.Text = $"Date of pairing: {litter.DateOfPairing}";
        this.BirthLabel.Text = $"Date of birth: {litter.DateOfBirth}";
        this.StillbornLabel.Text = $"Stillborn: {litter.Stillborn}";
        this.StillbornLabel.IsVisible = litter.Stillborn > 0;
        this.NotesLabel.Text = litter.Notes;
        this.NotesLabel.IsVisible = !string.IsNullOrEmpty(litter.Notes);

        var estimates = vm.Estimates;
        this.EstimatesSection.IsVisible = estimates.IsRelevant(vm.Now);
        this.EarliestBirthLabel.Text = $"Earliest birth: {estimates.EarliestDateOfBirth}";
        this.EarliestBirthLabel.IsVisible = estimates.EarliestDateOfBirth.HasValue;
        this.LatestBirthLabel.Text = $"Latest birth: {estimates.LatestDateOfBirth}";
        this.LatestBirthLabel.IsVisible = estimates.LatestDateOfBirth.HasValue;
        this.WeanedLabel.Text = $"Weaned after: {estimates.EarliestFullyWeanedDate}";
        this.WeanedLabel.IsVisible = estimates.EarliestFullyWeanedDate.HasValue;
        this.SeparateLabel.Text = $"Separate sexes after: {estimates.EarliestSeparateSexesDate}";
        this.SeparateLabel.IsVisible = estimates.EarliestSeparateSexesDate.HasValue;
        this.RehomeLabel.Text = $"Rehome after: {estimates.EarliestRehomeDate}";
        this.RehomeLabel.IsVisible = estimates.EarliestRehomeDate.HasValue;
    }

    private void OnEditClicked(object? sender, EventArgs e) => this.viewModel?.Edit();

    private void OnDamLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.viewModel?.Litter.DamId != null)
        {
            this.viewModel.OpenRatProfile(this.viewModel.Litter.DamId.Value);
        }
    }

    private void OnSireLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.viewModel?.Litter.SireId != null)
        {
            this.viewModel.OpenRatProfile(this.viewModel.Litter.SireId.Value);
        }
    }

    private void OnOffspringTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId)
        {
            this.viewModel?.OpenRatProfile(ratId);
        }
    }

    private async void OnAddDamClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.AddParent(Sex.Doe);
        }
    }

    private async void OnAddSireClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.AddParent(Sex.Buck);
        }
    }

    private async void OnFindDamClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var result = await ServiceHelper.GetRequiredService<IPickerService>()
            .PickRatAsync(new RatPickerRequest("Find a dam", Sex.Doe));
        if (result != null)
        {
            await this.viewModel.AssignDam(result);
            this.Refresh();
        }
    }

    private async void OnFindSireClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var result = await ServiceHelper.GetRequiredService<IPickerService>()
            .PickRatAsync(new RatPickerRequest("Find a sire", Sex.Buck));
        if (result != null)
        {
            await this.viewModel.AssignSire(result);
            this.Refresh();
        }
    }

    private async void OnAddOffspringClicked(object? sender, EventArgs e)
    {
        if (this.viewModel != null)
        {
            await this.viewModel.AddOffspring();
        }
    }

    private async void OnFindOffspringClicked(object? sender, EventArgs e)
    {
        if (this.viewModel == null)
        {
            return;
        }

        var result = await ServiceHelper.GetRequiredService<IPickerService>()
            .PickRatAsync(new RatPickerRequest("Find a rat", IsAssignedToLitter: false));
        if (result != null)
        {
            await this.viewModel.AddExistingOffspring(result);
            this.BindingContext = null;
            this.BindingContext = this.viewModel;
            this.Refresh();
        }
    }
}
