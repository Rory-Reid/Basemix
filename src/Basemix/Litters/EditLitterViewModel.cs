using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Shared;

namespace Basemix.Litters;

public class EditLitterViewModel : ConfirmingViewModel, IInitializableViewModel
{
    public ILittersRepository Repository { get; set; } = null!;
    public IRatsRepository RatsRepository { get; set; } = null!;
    public INavigator Nav { get; set; } = null!;

    public long Id { get; set; }

    public bool LitterLoaded { get; private set; }
    public Litter Litter { get; set; } = null!;

    public bool ShowRatSearch { get; set; }
    public Sex? RatSearchSex { get; set; }
    public bool? RatSearchIsAssignedToLitter { get; set; }
    public string RatSearchTerm { get; set; } = string.Empty;
    public List<RatSearchResult> RatSearchResults { get; set; } = new();
    public Func<RatSearchResult, Task> SetResult { get; set; } = _ => Task.CompletedTask;

    public bool HasDam => this.Litter.DamId != null;
    public bool HasDamName => !string.IsNullOrEmpty(this.Litter.DamName);
    public bool HasSire => this.Litter.SireId != null;
    public bool HasSireName => !string.IsNullOrEmpty(this.Litter.SireName);

    public async Task InitializeAsync()
    {
        var litter = await this.Repository.GetLitter(this.Id);
        if (litter == null)
        {
            return;
        }

        this.LitterLoaded = true;
        this.Litter = litter;
    }

    public string LitterName() => LitterNames.DisplayName(this.Litter);

    public async Task AddParent(Sex sex)
    {
        var rat = await Rat.Create(this.RatsRepository);
        rat.Sex = sex;
        await rat.Save(this.RatsRepository);

        await (sex switch
        {
            Sex.Buck => this.Litter.SetSire(this.Repository, rat),
            Sex.Doe => this.Litter.SetDam(this.Repository, rat),
            _ => throw new ArgumentOutOfRangeException(nameof(sex))
        });

        this.Nav.NavigateTo($"/rats/{rat.Id.Value}/edit");
    }

    public async Task RemoveParent(Sex sex)
    {
        await (sex switch
        {
            Sex.Buck => this.Litter.RemoveSire(this.Repository),
            Sex.Doe => this.Litter.RemoveDam(this.Repository),
            _ => throw new ArgumentOutOfRangeException(nameof(sex))
        });
    }

    public async Task AddOffspring()
    {
        await this.Litter.Save(this.Repository);
        var rat = await Rat.Create(this.RatsRepository);
        if (this.Litter.DateOfBirth != null)
        {
            rat.DateOfBirth = this.Litter.DateOfBirth;
            await rat.Save(this.RatsRepository);
        }

        await this.Litter.AddOffspring(this.Repository, rat);
        this.Nav.NavigateTo($"/rats/{rat.Id.Value}/edit");
    }

    public void EditOffspring(long ratId)
    {
        this.Nav.NavigateTo($"/rats/{ratId}/edit");
    }

    public void EditRat(long ratId) => this.EditOffspring(ratId);

    public async Task Search()
    {
        this.RatSearchResults = await this.RatsRepository.SearchRat(this.RatSearchTerm, sex: this.RatSearchSex,
            isAssignedToLitter: this.RatSearchIsAssignedToLitter);
    }

    public void OpenDamSearch()
    {
        this.RatSearchResults.Clear();
        this.RatSearchTerm = string.Empty;
        this.RatSearchSex = Sex.Doe;
        this.RatSearchIsAssignedToLitter = null;
        this.SetResult = async (rat) =>
        {
            await this.AssignDam(rat);
            this.ShowRatSearch = false;
        };
        this.ShowRatSearch = true;
    }

    public async Task AssignDam(RatSearchResult rat)
    {
        await this.Litter.SetDam(this.Repository, rat);
    }

    public void OpenSireSearch()
    {
        this.RatSearchResults.Clear();
        this.RatSearchTerm = string.Empty;
        this.RatSearchSex = Sex.Buck;
        this.RatSearchIsAssignedToLitter = null;
        this.SetResult = async (rat) =>
        {
            await this.AssignSire(rat);
            this.ShowRatSearch = false;
        };
        this.ShowRatSearch = true;
    }

    public async Task AssignSire(RatSearchResult rat)
    {
        await this.Litter.SetSire(this.Repository, rat);
    }

    public void OpenOffspringSearch()
    {
        this.RatSearchResults.Clear();
        this.RatSearchTerm = string.Empty;
        this.RatSearchSex = null;
        this.RatSearchIsAssignedToLitter = false;
        this.SetResult = async (rat) =>
        {
            await this.AddExistingOffspring(rat);
            this.ShowRatSearch = false;
        };
        this.ShowRatSearch = true;
    }

    public async Task AddExistingOffspring(RatSearchResult rat)
    {
        await this.Litter.AddOffspring(this.Repository, rat);
        if (this.Litter.DateOfBirth == null && rat.DateOfBirth != null)
        {
            this.Litter.DateOfBirth = rat.DateOfBirth;
            await this.Litter.Save(this.Repository);
        }
    }

    public async Task Save()
    {
        await this.Litter.Save(this.Repository);
        this.Nav.Back();
    }

    public ConfirmationPrompt DeleteLitterPrompt => new(
        "Delete litter?",
        $"This will permanently delete {this.LitterName()}. Any offspring will be kept but will no " +
        "longer be attached to this litter. This cannot be undone.",
        "Delete litter");

    public void RequestDeleteLitter() => this.RequestConfirmation(this.DeleteLitterPrompt, this.Delete);

    public async Task Delete()
    {
        await this.Repository.DeleteLitter(this.Litter.Id);
        this.Nav.NavigateTo("/litters");
    }

    public ConfirmationPrompt RemoveParentPrompt(Sex sex)
    {
        var (role, name) = sex switch
        {
            Sex.Buck => ("sire", this.Litter.SireName),
            Sex.Doe => ("dam", this.Litter.DamName),
            _ => throw new ArgumentOutOfRangeException(nameof(sex))
        };
        var parent = string.IsNullOrWhiteSpace(name) ? $"the {role}" : $"\"{name}\"";
        return new ConfirmationPrompt(
            $"Remove {role}?",
            $"This will remove {parent} as the {role} of this litter. The rat itself will not be deleted.",
            $"Remove {role}");
    }

    public void RequestRemoveParent(Sex sex) =>
        this.RequestConfirmation(this.RemoveParentPrompt(sex), () => this.RemoveParent(sex));

    public ConfirmationPrompt RemoveOffspringPrompt(Offspring rat)
    {
        var name = string.IsNullOrWhiteSpace(rat.Name) ? "this offspring" : $"\"{rat.Name}\"";
        return new ConfirmationPrompt(
            "Remove from litter?",
            $"This will remove {name} from this litter. The rat itself will not be deleted.",
            "Remove from litter");
    }

    public void RequestRemoveOffspring(Offspring rat) =>
        this.RequestConfirmation(this.RemoveOffspringPrompt(rat), () => this.RemoveOffspring(rat));

    public async Task RemoveOffspring(Offspring rat)
    {
        await this.Litter.RemoveOffspring(this.Repository, rat.Id);
    }
}
