using Clinova.Application.Common;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace Clinova.Components.Shared;

// Runs a use case from a screen and turns its failures into messages the user can act on.
public sealed class UiActions(ISnackbar snackbar, IStringLocalizer<SharedText> text, ILogger<UiActions> logger)
{
    public async Task<bool> RunAsync(Func<Task> action, string? success = null)
    {
        try
        {
            await action();
            if (success is not null) snackbar.Add(text[success], Severity.Success);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            snackbar.Add(Message(exception), Severity.Error);
            return false;
        }
    }

    public string Message(Exception exception)
    {
        switch (exception)
        {
            case UnauthorizedAccessException: return text["You are not allowed to do this."];
            case KeyNotFoundException: return text["Not found."];
            case var _ when exception.HasSafeMessage(): return text[exception.Message];
            default:
                logger.LogError(exception, "A screen action failed.");
                return text["Something went wrong. Please try again."];
        }
    }
}
