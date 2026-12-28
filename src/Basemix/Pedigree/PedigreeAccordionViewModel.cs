using System.Collections.ObjectModel;
using Basemix.Lib.Pedigrees;
using Basemix.Lib.Rats;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Pedigree;

public class PedigreeAccordionViewModel : ObservableObject
{
    private const int MaxDepth = 4;

    private readonly PedigreeExpansionState expansion = new();
    private Node? root;
    private Sex? rootSex;

    public ObservableCollection<PedigreeRow> Rows { get; } = new();

    public void Load(Node root, Sex? ratSex)
    {
        this.root = root;
        this.rootSex = ratSex;
        this.expansion.Reset();
        this.Rebuild();
    }

    public void Toggle(string path)
    {
        this.expansion.Toggle(path);
        this.Rebuild();
    }

    public void ExpandAll()
    {
        this.expansion.ExpandAll();
        this.Rebuild();
    }

    public void CollapseAll()
    {
        this.expansion.CollapseAll();
        this.Rebuild();
    }

    private void Rebuild()
    {
        this.Rows.Clear();
        if (this.root == null)
        {
            return;
        }

        this.AddNode(this.root, 0, "root", true, this.rootSex);
    }

    private void AddNode(Node? value, int depth, string path, bool isRoot, Sex? nodeSex)
    {
        this.expansion.Register(path, depth);

        var hasChildren = depth < MaxDepth && value != null && (value.Sire != null || value.Dam != null);
        var isExpanded = hasChildren && this.expansion.IsExpanded(path);
        var isDoe = nodeSex == Sex.Doe;
        var displayName = value == null
            ? "Unknown"
            : !string.IsNullOrWhiteSpace(value.Name)
                ? value.Name
                : isRoot
                    ? "Unnamed rat"
                    : "Unnamed";

        var relationship = isRoot
            ? "Current rat"
            : depth switch
            {
                1 => isDoe ? "Dam" : "Sire",
                2 => isDoe ? "Granddam" : "Grandsire",
                3 => isDoe ? "Great-granddam" : "Great-grandsire",
                _ => isDoe ? "Great-great-granddam" : "Great-great-grandsire"
            };

        long? ratId = value?.Id is { IsAnonymous: false } id ? id.Value : null;

        this.Rows.Add(new PedigreeRow
        {
            Path = path,
            Depth = depth,
            IsRoot = isRoot,
            IsDoe = isDoe,
            HasChildren = hasChildren,
            IsExpanded = isExpanded,
            DisplayName = displayName,
            Variety = value?.Variety,
            RelationshipLabel = relationship,
            RatId = ratId,
            IsUnknown = value == null
        });

        if (hasChildren && isExpanded)
        {
            this.AddNode(value!.Sire, depth + 1, $"{path}s", false, Sex.Buck);
            this.AddNode(value.Dam, depth + 1, $"{path}d", false, Sex.Doe);
        }
    }
}

public class PedigreeRow
{
    public required string Path { get; init; }
    public int Depth { get; init; }
    public bool IsRoot { get; init; }
    public bool IsDoe { get; init; }
    public bool HasChildren { get; init; }
    public bool IsExpanded { get; init; }
    public required string DisplayName { get; init; }
    public string? Variety { get; init; }
    public required string RelationshipLabel { get; init; }
    public long? RatId { get; init; }
    public bool IsUnknown { get; init; }

    public string ToggleGlyph => this.IsExpanded ? "▾" : "▸";
    public bool HasRatLink => this.RatId != null;
}
