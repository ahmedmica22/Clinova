using Clinova.Application.Common;
using Microsoft.AspNetCore.SignalR;

namespace Clinova.Presentation.Hubs;

// Patient tokens carry the account id as "sub", which SignalR does not read by default.
public sealed class AccountIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User.UserId();
}
