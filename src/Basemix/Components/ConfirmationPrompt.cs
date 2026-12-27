namespace Basemix.Components;

/// <summary>
/// A request for the user to explicitly confirm a destructive action.
/// </summary>
public record ConfirmationPrompt(
    string Title,
    string Message,
    string ConfirmText = "Delete",
    string CancelText = "Cancel");
