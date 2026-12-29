using Basemix.Lib.Settings.Persistence;
using Basemix.Shared;

namespace Basemix.Settings;

/// <summary>
/// Observable display row for a death reason, binding presentation flags without page formatting.
/// </summary>
public sealed class DeathReasonRow : ObservableViewModel
{
    private DeathReason source;

    public DeathReasonRow(DeathReason source)
    {
        this.source = source;
    }

    public DeathReason Source => this.source;
    public string Reason => this.Source.Reason;
    public bool IsHidden => this.source.Hidden;
    public bool CanRename => !this.Source.IsBuiltin;
    public bool CanDelete => !this.Source.IsBuiltin;
    public string TypeLabel => this.Source.IsBuiltin ? "Built-in" : "Custom";

    /// <summary>
    /// Applies an updated death reason (for example hide/restore) without replacing the bound row
    /// instance, so CollectionView only re-renders that one row.
    /// </summary>
    public void Update(DeathReason updated)
    {
        this.source = updated;
        this.OnPropertyChanged(nameof(this.Source));
        this.OnPropertyChanged(nameof(this.IsHidden));
    }
}
