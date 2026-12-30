using Clinova.Application.DTOs;

namespace Clinova.Components.Shared;

public static class AccountResults
{
    // A refused account change is shown to the user like any other refused action.
    public static void EnsureSucceeded(this AccountResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors));
    }
}
