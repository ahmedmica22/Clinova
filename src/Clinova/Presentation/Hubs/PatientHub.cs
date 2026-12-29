using Microsoft.AspNetCore.SignalR;

namespace Clinova.Presentation.Hubs;

// Server-to-patient only: clients receive "changed" and then fetch through the API.
public sealed class PatientHub : Hub;
