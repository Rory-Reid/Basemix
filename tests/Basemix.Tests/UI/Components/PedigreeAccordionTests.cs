using Basemix.Components.Pedigree;
using Basemix.Pedigree;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Rats;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Basemix.Tests.UI.Components;

public class PedigreeAccordionTests
{
    [Fact]
    public async Task Renders_root_and_parents_expanded_with_deeper_ancestors_collapsed()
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
                    Sire = new Node {Id = 6, Name = "Great-grandsire"}
                }
            },
            Dam = new Node
            {
                Id = 4,
                Name = "Dam",
                Dam = new Node {Id = 5, Name = "Granddam"}
            }
        };

        var html = await RenderAsync(root, Sex.Doe);

        html.ShouldContain("Subject");
        html.ShouldContain("Sire");
        html.ShouldContain("Dam");
        html.ShouldContain("Grandsire");
        html.ShouldContain("Granddam");
        html.ShouldContain("aria-expanded=\"true\"");
        html.ShouldContain("aria-expanded=\"false\"");
    }

    [Fact]
    public async Task Linked_rats_render_explicit_profile_links_and_unknown_rats_do_not()
    {
        var root = new Node
        {
            Id = 10,
            Name = "Subject",
            Sire = new Node {Id = 20, Name = "Linked Sire"},
            Dam = null
        };

        var html = await RenderAsync(root, Sex.Buck);

        html.ShouldContain("href=\"/rats/10\"");
        html.ShouldContain("href=\"/rats/20\"");
        html.ShouldContain("View");
        html.ShouldContain("Unknown");
        html.ShouldNotContain("href=\"/rats/0\"");
    }

    [Fact]
    public async Task Shows_expand_and_collapse_all_controls()
    {
        var html = await RenderAsync(new Node {Id = 1, Name = "Subject"}, Sex.Buck);

        html.ShouldContain("Expand all");
        html.ShouldContain("Collapse all");
    }

    [Fact]
    public void Expansion_state_expands_and_collapses_all_registered_paths()
    {
        var state = new PedigreeExpansionState();
        var changes = 0;
        state.Changed += () => changes++;

        state.Register("root", 0);
        state.Register("roots", 1);
        state.Register("rootsd", 2);
        state.Register("rootsds", 3);

        state.IsExpanded("root").ShouldBeTrue();
        state.IsExpanded("roots").ShouldBeTrue();
        state.IsExpanded("rootsd").ShouldBeFalse();

        state.Toggle("rootsd");
        state.IsExpanded("rootsd").ShouldBeTrue();
        state.Toggle("roots");
        state.IsExpanded("roots").ShouldBeFalse();

        state.ExpandAll();
        state.IsExpanded("root").ShouldBeTrue();
        state.IsExpanded("roots").ShouldBeTrue();
        state.IsExpanded("rootsd").ShouldBeTrue();
        state.IsExpanded("rootsds").ShouldBeTrue();

        state.CollapseAll();
        state.IsExpanded("root").ShouldBeFalse();
        state.IsExpanded("roots").ShouldBeFalse();
        state.IsExpanded("rootsd").ShouldBeFalse();
        state.IsExpanded("rootsds").ShouldBeFalse();

        changes.ShouldBe(4);
    }

    [Fact]
    public async Task Shows_relationship_labels_and_variety()
    {
        var root = new Node
        {
            Id = 10,
            Name = "Subject",
            Variety = "Hooded",
            Sire = new Node {Id = 20, Name = "Dad", Variety = "Berkshire"},
            Dam = new Node {Id = 30, Name = "Mum", Variety = "Roan"}
        };

        var html = await RenderAsync(root, Sex.Buck);

        html.ShouldContain("Current rat");
        html.ShouldContain("Sire");
        html.ShouldContain("Dam");
        html.ShouldContain("Hooded");
        html.ShouldContain("Berkshire");
        html.ShouldContain("Roan");
    }

    private static async Task<string> RenderAsync(Node root, Sex sex)
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<PedigreeAccordion>(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(PedigreeAccordion.Rat)] = root,
                    [nameof(PedigreeAccordion.RatSex)] = sex
                }));
            return output.ToHtmlString();
        });
    }
}
