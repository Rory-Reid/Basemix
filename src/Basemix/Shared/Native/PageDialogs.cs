using Basemix.Shared;

namespace Basemix.Shared.Native;

public static class PageDialogs
{
    public static Task<bool> ConfirmAsync(this Page page, ConfirmationPrompt prompt) =>
        page.DisplayAlertAsync(prompt.Title, prompt.Message, prompt.ConfirmText, prompt.CancelText);

    public static Task ShowErrorAsync(this Page page, string message, string title = "Something went wrong") =>
        page.DisplayAlertAsync(title, message, "OK");
}
