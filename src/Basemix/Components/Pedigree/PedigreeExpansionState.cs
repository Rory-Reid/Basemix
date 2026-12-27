namespace Basemix.Components.Pedigree;

public class PedigreeExpansionState
{
    private const int DefaultExpandedDepth = 1;

    private readonly HashSet<string> registeredPaths = new();
    private readonly HashSet<string> expandedPaths = new();

    public event Action? Changed;

    public bool IsExpanded(string path) => this.expandedPaths.Contains(path);

    public void Register(string path, int depth)
    {
        if (!this.registeredPaths.Add(path))
        {
            return;
        }

        if (depth <= DefaultExpandedDepth)
        {
            this.expandedPaths.Add(path);
        }
    }

    public void Toggle(string path)
    {
        if (!this.expandedPaths.Add(path))
        {
            this.expandedPaths.Remove(path);
        }

        this.NotifyChanged();
    }

    public void ExpandAll()
    {
        this.expandedPaths.UnionWith(this.registeredPaths);
        this.NotifyChanged();
    }

    public void CollapseAll()
    {
        this.expandedPaths.Clear();
        this.NotifyChanged();
    }

    public void Reset()
    {
        this.registeredPaths.Clear();
        this.expandedPaths.Clear();
    }

    private void NotifyChanged() => this.Changed?.Invoke();
}
