using Microsoft.AspNetCore.SignalR;

namespace Clinova.Presentation.Hubs;

// Patient connections are authorized here. Business events are added in Phase 09.
public sealed class PatientHub : Hub;
