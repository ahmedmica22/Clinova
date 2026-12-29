using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Presentation.LiveUpdates;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace Clinova.Components.Shared;

// Loading, errors and live refresh, shared by every data screen.
public abstract class PageBase : ComponentBase, IDisposable
{
    [CascadingParameter] private Task<AuthenticationState> Authentication { get; set; } = default!;
    [Inject] private LiveFeed Feed { get; set; } = default!;
    [Inject] protected UiActions Ui { get; set; } = default!;
    [Inject] protected IStringLocalizer<SharedText> Text { get; set; } = default!;

    protected ClaimsPrincipal User { get; private set; } = new();
    protected bool Loading { get; private set; } = true;
    protected string? Error { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        User = (await Authentication).User;
        // Prerendering only draws the frame; data is read once, when the page is interactive.
        if (!RendererInfo.IsInteractive) return;
        if (RefreshesLive) Feed.Published += OnPublished;
        await ReloadAsync();
    }

    protected abstract Task LoadAsync();

    protected virtual bool RefreshesLive => true;

    protected async Task ReloadAsync()
    {
        try
        {
            await LoadAsync();
            Error = null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Error = Ui.Message(exception);
        }
        Loading = false;
    }

    // Runs a change and shows the fresh data.
    protected async Task ActAsync(Func<Task> action, string success = "Saved.")
    {
        if (await Ui.RunAsync(action, success)) await ReloadAsync();
    }

    private void OnPublished(IReadOnlyCollection<string> userIds, LiveUpdate update)
    {
        if (User.UserId() is not { } id || !userIds.Contains(id)) return;
        _ = InvokeAsync(async () =>
        {
            await ReloadAsync();
            StateHasChanged();
        });
    }

    public void Dispose()
    {
        Feed.Published -= OnPublished;
        GC.SuppressFinalize(this);
    }
}
