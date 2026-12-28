using CommunityToolkit.Mvvm.ComponentModel;

namespace Basemix.Shared;

/// <summary>
/// Base class for ViewModels that ask the user to confirm an action before running it.
/// The host presents <see cref="PendingConfirmation"/> and calls <see cref="ConfirmPendingAction"/>
/// or <see cref="CancelPendingAction"/>.
/// </summary>
public abstract class ConfirmingViewModel : ObservableObject
{
    private ConfirmationPrompt? pendingConfirmation;
    private Func<Task>? pendingConfirmationAction;

    public ConfirmationPrompt? PendingConfirmation
    {
        get => this.pendingConfirmation;
        private set => this.SetProperty(ref this.pendingConfirmation, value);
    }

    protected void RequestConfirmation(ConfirmationPrompt prompt, Func<Task> action)
    {
        this.PendingConfirmation = prompt;
        this.pendingConfirmationAction = action;
    }

    public async Task ConfirmPendingAction()
    {
        var action = this.pendingConfirmationAction;
        if (action == null)
        {
            this.CancelPendingAction();
            return;
        }

        try
        {
            await action();
        }
        finally
        {
            this.CancelPendingAction();
        }
    }

    public void CancelPendingAction()
    {
        this.PendingConfirmation = null;
        this.pendingConfirmationAction = null;
    }
}
