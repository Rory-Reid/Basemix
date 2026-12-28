using Basemix.Lib.Pedigrees;
using Basemix.Lib.Rats;
using Basemix.Pedigree;
using Shouldly;

namespace Basemix.Tests.Pedigree;

public class PedigreeAccordionViewModelTests
{
    private static Node CreateTree() => new()
    {
        Id = 1,
        Name = "Subject",
        Sire = new Node
        {
            Id = 2,
            Name = "Sire",
            Sire = new Node { Id = 3, Name = "Grandsire" }
        },
        Dam = new Node { Id = 4, Name = "Dam" }
    };

    [Fact]
    public void Flattens_root_and_parents_with_tree_prefixes()
    {
        var vm = new PedigreeAccordionViewModel();
        vm.Load(CreateTree(), Sex.Buck);

        vm.Rows.Select(r => r.DisplayName).ShouldBe(new[] { "Subject", "Sire", "Grandsire", "Unknown", "Dam" });
        vm.Rows[0].TreePrefix.ShouldBe(string.Empty);
        vm.Rows[1].TreePrefix.ShouldBe("├─ ");
        vm.Rows[2].TreePrefix.ShouldBe("│  ├─ ");
        vm.Rows[3].TreePrefix.ShouldBe("│  └─ ");
        vm.Rows[4].TreePrefix.ShouldBe("└─ ");
        vm.Rows[1].HasChildren.ShouldBeTrue();
        vm.Rows[1].IsExpanded.ShouldBeTrue();
    }

    [Fact]
    public void Expands_and_collapses_descendants_with_guide_prefixes()
    {
        var vm = new PedigreeAccordionViewModel();
        vm.Load(CreateTree(), Sex.Buck);

        vm.Toggle(vm.Rows[1].Path); // collapse sire

        vm.Rows.Select(r => r.DisplayName).ShouldBe(new[] { "Subject", "Sire", "Dam" });
        vm.Toggle(vm.Rows[1].Path); // expand sire again

        vm.Rows.Select(r => r.DisplayName).ShouldBe(new[] { "Subject", "Sire", "Grandsire", "Unknown", "Dam" });
        vm.Rows[2].TreePrefix.ShouldBe("│  ├─ ");
        vm.Rows[3].TreePrefix.ShouldBe("│  └─ ");
    }

    [Fact]
    public void Colours_root_and_parents_by_sex()
    {
        var vm = new PedigreeAccordionViewModel();
        vm.Load(CreateTree(), Sex.Buck);

        vm.Rows[0].AccentColour.ShouldBe("#08B1CF");
        vm.Rows[1].AccentColour.ShouldBe("#0A53BE");
        vm.Rows[2].AccentColour.ShouldBe("#0A53BE");
        vm.Rows[4].AccentColour.ShouldBe("#D63384");
    }

    [Fact]
    public void Expand_all_and_collapse_all_update_rows()
    {
        var vm = new PedigreeAccordionViewModel();
        vm.Load(CreateTree(), Sex.Buck);

        vm.CollapseAll();
        vm.Rows.Count.ShouldBe(1);

        vm.ExpandAll();
        vm.Rows.Select(r => r.DisplayName).ShouldContain("Grandsire");
    }
}
