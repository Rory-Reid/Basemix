using Basemix.Services;

namespace Basemix.Owners.Native;

[QueryProperty(nameof(OwnerId), "id")]
public partial class OwnerProfilePage : ContentPage
{
    private OwnerProfileViewModel? viewModel;

    public OwnerProfilePage()
    {
        this.InitializeComponent();
    }

    public string OwnerId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        this.BindingContext = null;
        this.viewModel = ServiceHelper.GetRequiredService<OwnerProfileViewModel>();
        if (long.TryParse(this.OwnerId, out var id))
        {
            this.viewModel.Id = id;
        }

        await Task.Run(() => this.viewModel.InitializeAsync());
        this.BindingContext = this.viewModel;

        this.Body.IsVisible = this.viewModel.OwnerLoaded;
        this.Missing.IsVisible = !this.viewModel.OwnerLoaded;
        if (this.viewModel.OwnerLoaded)
        {
            this.Refresh();
        }
    }

    private void Refresh()
    {
        if (this.viewModel == null)
        {
            return;
        }

        var owner = this.viewModel.Owner;
        this.OwnerNameLabel.Text = string.IsNullOrWhiteSpace(owner.Name) ? "Unnamed owner" : owner.Name.Trim();

        var hasEmail = !string.IsNullOrWhiteSpace(owner.Email);
        this.EmailRow.IsVisible = hasEmail;
        this.EmailValue.Text = owner.Email;

        var hasPhone = !string.IsNullOrWhiteSpace(owner.Phone);
        this.PhoneRow.IsVisible = hasPhone;
        this.PhoneValue.Text = owner.Phone;

        var hasNotes = !string.IsNullOrWhiteSpace(owner.Notes);
        this.NotesRow.IsVisible = hasNotes;
        this.NotesValue.Text = owner.Notes;

        this.NoContactLabel.IsVisible = !hasEmail && !hasPhone && !hasNotes;
        this.NoRatsLabel.IsVisible = owner.Rats.Count == 0;
    }

    private void OnEditClicked(object? sender, EventArgs e)
    {
        this.viewModel?.Edit();
    }

    private void OnRatTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId)
        {
            this.viewModel?.OpenRatProfile(ratId);
        }
    }

    private async void OnEmailTapped(object? sender, TappedEventArgs e)
    {
        var email = this.viewModel?.Owner.Email;
        if (!string.IsNullOrWhiteSpace(email))
        {
            await Launcher.Default.OpenAsync($"mailto:{email}");
        }
    }

    private async void OnPhoneTapped(object? sender, TappedEventArgs e)
    {
        var phone = this.viewModel?.Owner.Phone;
        if (!string.IsNullOrWhiteSpace(phone))
        {
            await Launcher.Default.OpenAsync($"tel:{phone}");
        }
    }

    private async void OnMissingBackClicked(object? sender, EventArgs e)
    {
        if (Shell.Current.Navigation.NavigationStack.Count > 1)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
