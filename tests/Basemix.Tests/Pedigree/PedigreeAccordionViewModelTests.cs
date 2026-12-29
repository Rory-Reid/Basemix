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
    public void Exposes_semantic_roles_for_root_parents_and_unknown_nodes()
    {
        var vm = new PedigreeAccordionViewModel();
        vm.Load(CreateTree(), Sex.Buck);

        var rows = vm.Rows;
        rows[0].ShouldSatisfyAllConditions(
            row => row.IsRoot.ShouldBeTrue(),
            row => row.IsUnknown.ShouldBeFalse(),
            row => row.IsBuck.ShouldBeTrue(),
            row => row.IsDoe.ShouldBeFalse());
        rows[1].ShouldSatisfyAllConditions(
            row => row.IsRoot.ShouldBeFalse(),
            row => row.IsUnknown.ShouldBeFalse(),
            row => row.IsBuck.ShouldBeTrue(),
            row => row.IsDoe.ShouldBeFalse());
        rows[2].ShouldSatisfyAllConditions(
            row => row.IsRoot.ShouldBeFalse(),
            row => row.IsUnknown.ShouldBeFalse(),
            row => row.IsBuck.ShouldBeTrue());
        rows[3].ShouldSatisfyAllConditions(
            row => row.IsUnknown.ShouldBeTrue(),
            row => row.IsRoot.ShouldBeFalse());
        rows[4].ShouldSatisfyAllConditions(
            row => row.IsRoot.ShouldBeFalse(),
            row => row.IsUnknown.ShouldBeFalse(),
            row => row.IsDoe.ShouldBeTrue(),
            row => row.IsBuck.ShouldBeFalse());
    }

    [Fact]
    public void Exposes_expansion_state_for_toggle_rendering()
    {
        var vm = new PedigreeAccordionViewModel();
        vm.Load(CreateTree(), Sex.Buck);

        vm.Rows[1].HasChildren.ShouldBeTrue();
        vm.Rows[1].IsExpanded.ShouldBeTrue();
        vm.Rows[2].HasChildren.ShouldBeFalse();
        vm.Rows[2].IsExpanded.ShouldBeFalse();

        vm.Toggle(vm.Rows[1].Path);

        vm.Rows[1].IsExpanded.ShouldBeFalse();
    }

    [Fact]
    public void Replacing_rows_raises_property_changed()
    {
        var vm = new PedigreeAccordionViewModel();
        vm.Load(CreateTree(), Sex.Buck);
        var changes = new List<string?>();
        vm.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        vm.CollapseAll();

        changes.ShouldContain(nameof(PedigreeAccordionViewModel.Rows));
        vm.Rows.Count.ShouldBe(1);
    }

    [Fact]
    public void Expand_all_expands_every_generation_in_one_pass()
    {
        var root = new Node
        {
            Id = 1,
            Name = "Subject",
            Sire = new Node
            {
                Id = 2,
                Name = "Sire",
                Sire = new Node
                {
                    Id = 3,
                    Name = "Grandsire",
                    Sire = new Node
                    {
                        Id = 4,
                        Name = "Great-grandsire",
                        Sire = new Node { Id = 5, Name = "Great-great-grandsire" }
                    }
                }
            }
        };
        var vm = new PedigreeAccordionViewModel();
        vm.Load(root, Sex.Buck);

        vm.ExpandAll();

        vm.Rows.Select(r => r.DisplayName).ShouldContain("Great-grandsire");
        vm.Rows.Select(r => r.DisplayName).ShouldContain("Great-great-grandsire");
        vm.Rows.Max(r => r.Depth).ShouldBe(4);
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
