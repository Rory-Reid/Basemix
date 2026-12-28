using Basemix.Lib.Pedigrees;
using Basemix.Lib.Rats;
using Basemix.Shared;

namespace Basemix.Pedigree;

public class PedigreeAccordionViewModel : ObservableViewModel
{
    private const int MaxDepth = 4;

    private readonly PedigreeExpansionState expansion = new();
    private Node? root;
    private Sex? rootSex;

    private List<PedigreeRow> rows = new();

    public List<PedigreeRow> Rows
    {
        get => this.rows;
        private set => this.SetProperty(ref this.rows, value);
    }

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
        if (this.root != null)
        {
            this.RegisterAllPaths(this.root, 0, "root");
        }

        this.expansion.ExpandAll();
        this.Rebuild();
    }

    private void RegisterAllPaths(Node? value, int depth, string path)
    {
        this.expansion.Register(path, depth);
        var hasChildren = depth < MaxDepth && value != null && (value.Sire != null || value.Dam != null);
        if (!hasChildren)
        {
            return;
        }

        this.RegisterAllPaths(value!.Sire, depth + 1, $"{path}s");
        this.RegisterAllPaths(value.Dam, depth + 1, $"{path}d");
    }

    public void CollapseAll()
    {
        this.expansion.CollapseAll();
        this.Rebuild();
    }

    private void Rebuild()
    {
        var rows = new List<PedigreeRow>();
        if (this.root != null)
        {
            this.AddNode(rows, this.root, 0, "root", true, this.rootSex, string.Empty, false);
        }

        this.Rows = rows;
    }

    private void AddNode(List<PedigreeRow> rows, Node? value, int depth, string path, bool isRoot, Sex? nodeSex, string ancestorPrefix, bool isLast)
    {
        this.expansion.Register(path, depth);

        var hasChildren = depth < MaxDepth && value != null && (value.Sire != null || value.Dam != null);
        var isExpanded = hasChildren && this.expansion.IsExpanded(path);
        var isDoe = nodeSex == Sex.Doe;
        var isBuck = nodeSex == Sex.Buck;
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

        var connector = isRoot ? string.Empty : isLast ? "└─ " : "├─ ";
        var treePrefix = isRoot ? string.Empty : ancestorPrefix + connector;
        var childPrefix = ancestorPrefix + (isRoot ? string.Empty : isLast ? "   " : "│  ");

        rows.Add(new PedigreeRow
        {
            Path = path,
            Depth = depth,
            IsRoot = isRoot,
            IsDoe = isDoe,
            IsBuck = isBuck,
            HasChildren = hasChildren,
            IsExpanded = isExpanded,
            DisplayName = displayName,
            Variety = value?.Variety,
            RelationshipLabel = relationship,
            RatId = ratId,
            IsUnknown = value == null,
            TreePrefix = treePrefix
        });

        if (hasChildren && isExpanded)
        {
            this.AddNode(rows, value!.Sire, depth + 1, $"{path}s", false, Sex.Buck, childPrefix, false);
            this.AddNode(rows, value.Dam, depth + 1, $"{path}d", false, Sex.Doe, childPrefix, true);
        }
    }
}

public class PedigreeRow
{
    public required string Path { get; init; }
    public int Depth { get; init; }
    public bool IsRoot { get; init; }
    public bool IsDoe { get; init; }
    public bool IsBuck { get; init; }
    public bool HasChildren { get; init; }
    public bool IsExpanded { get; init; }
    public required string DisplayName { get; init; }
    public string? Variety { get; init; }
    public required string RelationshipLabel { get; init; }
    public long? RatId { get; init; }
    public bool IsUnknown { get; init; }
    public required string TreePrefix { get; init; }

    public bool HasRatLink => this.RatId != null;
    public bool HasTreePrefix => !string.IsNullOrEmpty(this.TreePrefix);
    public bool HasVariety => !string.IsNullOrWhiteSpace(this.Variety);
}
