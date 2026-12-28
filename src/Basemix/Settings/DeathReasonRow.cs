using Basemix.Lib.Settings.Persistence;
using Basemix.Shared;

namespace Basemix.Settings;

/// <summary>
/// Observable display row for a death reason, binding presentation flags without page formatting.
/// </summary>
public sealed class DeathReasonRow : ObservableViewModel
{
    public DeathReasonRow(DeathReason source)
    {
        this.Source = source;
    }

    public DeathReason Source { get; }
    public string Reason => this.Source.Reason;
    public bool IsHidden => this.Source.Hidden;
    public bool CanRename => !this.Source.IsBuiltin;
    public bool CanDelete => !this.Source.IsBuiltin;
    public string TypeLabel => this.Source.IsBuiltin ? "Built-in" : "Custom";
}
