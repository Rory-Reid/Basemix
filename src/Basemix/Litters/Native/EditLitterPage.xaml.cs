using Basemix.Lib.Litters;
using Basemix.Lib.Rats;
using Basemix.Services;
using Basemix.Shared;
using Basemix.Shared.Native;

namespace Basemix.Litters.Native;

[QueryProperty(nameof(LitterId), "id")]
public partial class EditLitterPage : ContentPage
{
    private EditLitterViewModel? viewModel;
    private bool reloadOnReturn;

    public EditLitterPage()
    {
        this.InitializeComponent();
    }

    public string LitterId { get; set; } = string.Empty;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var isNew = this.viewModel == null;
        if (isNew)
        {
            this.viewModel = ServiceHelper.GetRequiredService<EditLitterViewModel>();
            if (long.TryParse(this.LitterId, out var id))
            {
                this.viewModel.Id = id;
            }

        }
        else if (!this.reloadOnReturn)
        {
            return;
        }

        if (this.viewModel == null)
        {
            return;
        }

        this.reloadOnReturn = false;
        var draft = isNew ? null : SnapshotDraft(this.viewModel.Litter);
        this.BindingContext = null;
        await Task.Run(() => this.viewModel.InitializeAsync());

        this.Body.IsVisible = this.viewModel.LitterLoaded;
        this.Missing.IsVisible = !this.viewModel.LitterLoaded;
        if (!this.viewModel.LitterLoaded)
        {
            return;
        }

        if (draft != null)
        {
            ApplyDraft(draft, this.viewModel.Litter);
        }

        this.BindingContext = this.viewModel;
        this.StillbornEntry.Text = this.viewModel.Litter.Stillborn.ToString();
        this.RefreshParents();
    }

    private static LitterDraft SnapshotDraft(Litter litter) => new(
        litter.Name,
        litter.BredByMe,
        litter.DateOfPairing,
        litter.DateOfBirth,
        litter.Stillborn,
        litter.Notes);

    private static void ApplyDraft(LitterDraft draft, Litter litter)
    {
        litter.Name = draft.Name;
        litter.BredByMe = draft.BredByMe;
        litter.DateOfPairing = draft.DateOfPairing;
        litter.DateOfBirth = draft.DateOfBirth;
        litter.Stillborn = draft.Stillborn;
        litter.Notes = draft.Notes;
    }

    private void RefreshParents()
    {
        if (this.viewModel is not { LitterLoaded: true })
        {
            return;
        }

        var vm = this.viewModel;
        var litter = vm.Litter;

        this.DamLabel.IsVisible = vm.HasDam;
        this.DamLabel.Text = litter.DamName ?? "Unnamed Dam";
        this.RemoveDamButton.IsVisible = vm.HasDam;
        this.DamActions.IsVisible = !vm.HasDam;

        this.SireLabel.IsVisible = vm.HasSire;
        this.SireLabel.Text = litter.SireName ?? "Unnamed Sire";
        this.RemoveSireButton.IsVisible = vm.HasSire;
        this.SireActions.IsVisible = !vm.HasSire;
    }

    private void OnDamLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true } vm && vm.Litter.DamId is { } damId)
        {
            this.reloadOnReturn = true;
            vm.EditRat(damId.Value);
        }
    }

    private void OnSireLabelTapped(object? sender, TappedEventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true } vm && vm.Litter.SireId is { } sireId)
        {
            this.reloadOnReturn = true;
            vm.EditRat(sireId.Value);
        }
    }

    private async void OnRemoveDamClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true } vm && await this.ConfirmAsync(vm.RemoveParentPrompt(Sex.Doe)))
        {
            await vm.RemoveParent(Sex.Doe);
            this.RefreshAfterMutation();
        }
    }

    private async void OnRemoveSireClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true } vm && await this.ConfirmAsync(vm.RemoveParentPrompt(Sex.Buck)))
        {
            await vm.RemoveParent(Sex.Buck);
            this.RefreshAfterMutation();
        }
    }

    private async void OnAddDamClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true })
        {
            this.reloadOnReturn = true;
            await this.viewModel.AddParent(Sex.Doe);
        }
    }

    private async void OnAddSireClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true })
        {
            this.reloadOnReturn = true;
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
            this.RefreshParents();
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
            this.RefreshParents();
        }
    }

    private void OnOffspringTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is long ratId && this.viewModel != null)
        {
            this.reloadOnReturn = true;
            this.viewModel.EditOffspring(ratId);
        }
    }

    private async void OnRemoveOffspringClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Offspring rat } && this.viewModel is { LitterLoaded: true } vm &&
            await this.ConfirmAsync(vm.RemoveOffspringPrompt(rat)))
        {
            await vm.RemoveOffspring(rat);
            this.RefreshAfterMutation();
        }
    }

    private async void OnAddOffspringClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true })
        {
            this.reloadOnReturn = true;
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
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is not { LitterLoaded: true })
        {
            return;
        }

        if (int.TryParse(this.StillbornEntry.Text, out var stillborn))
        {
            this.viewModel.Litter.Stillborn = stillborn;
        }

        await this.viewModel.Save();
    }

    private void RefreshAfterMutation()
    {
        if (this.viewModel == null)
        {
            return;
        }

        this.BindingContext = null;
        this.BindingContext = this.viewModel;
        this.RefreshParents();
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (this.viewModel is { LitterLoaded: true } vm && await this.ConfirmAsync(vm.DeleteLitterPrompt))
        {
            await vm.Delete();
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

public record LitterDraft(string? Name, bool BredByMe, DateOnly? DateOfPairing, DateOnly? DateOfBirth, int Stillborn, string? Notes);
