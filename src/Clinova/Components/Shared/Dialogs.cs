using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace Clinova.Components.Shared;

public static class Dialogs
{
    // Opens an input dialog and returns what the user saved, or null when cancelled.
    public static async Task<TResult?> AskAsync<TDialog, TResult>(this IDialogService dialogs, string title,
        DialogParameters<TDialog>? parameters = null) where TDialog : IComponent where TResult : class
    {
        var reference = await dialogs.ShowAsync<TDialog>(title, parameters ?? []);
        var result = await reference.Result;
        return result is { Canceled: false } ? result.Data as TResult : null;
    }

    public static async Task<bool> ConfirmAsync(this IDialogService dialogs, IStringLocalizer<SharedText> text,
        string message) =>
        await dialogs.ShowMessageBoxAsync(text["Please confirm"], text[message], yesText: text["Yes"],
            cancelText: text["Cancel"]) == true;
}
