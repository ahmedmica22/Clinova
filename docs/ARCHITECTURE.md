# Architecture & coding standards

## Hosting and dependency flow

One .NET project and production assembly: Clinova. Blazor Web App configured for InteractiveServer (not WebAssembly), MudBlazor, controller API endpoints and authorized application SignalR hubs share one ASP.NET Core host and SQL Server database.

Patient mobile -> HTTP API controller -> Application use case -> Domain + infrastructure ports -> EF Core.  
Management browser -> Blazor server circuit -> Razor component -> same Application use case -> Domain + infrastructure ports -> EF Core.

Do not make Blazor send HTTP calls to its own backend by default. Do not bypass authorization when using direct service calls. Resolve authenticated actor identity consistently across HTTP and circuit entry points; never trust actor IDs from requests alone.

Dependency direction: Presentation depends on Application; Application depends on Domain; Infrastructure implements Application ports and can reference Domain. Program.cs wires them together. Single assembly means namespace discipline and review enforce boundaries, not project references. Use a small persistence interface/use-case-specific ports where this boundary needs them; do not force a generic repository or a custom UoW wrapper.

Persistence boundary: use cases receive IClinovaDbContextFactory and IClinovaDbContext (Application/Interfaces). Application references EF Core abstractions (DbSet, queries, transactions) but not Infrastructure. Identity data is read through the UserAccounts and UserRoleNames projections. Account use cases are exposed through IRegistrationService, ISignInService and IAccountService and implemented by the Identity adapters in Infrastructure.Identity; they share a scoped context with UserManager, so call them from request scopes, not from a long-lived Blazor circuit. Application/Services holds one service per use case, Application/DTOs the contracts, and Application/Common the internal rules they share. Dependency registration lives in Extensions, one file per concern. Each controller serves one audience and responsibility. Shared actor checks live in Application.Common.AccessControl, clinic time rules in Domain.ClinicTime, and the current time comes from TimeProvider.

## Folder layout and naming

Use the canonical target structure in docs/FOLDER_STRUCTURE.md. The single application is at src/Clinova/Clinova.csproj; solution at repository root, database ClinovaDb, root namespace Clinova. React Native stays separate under mobile/ and is created in Phase 11. Preserve any framework-required generated Identity/Blazor files in appropriate locations; do not create unused folders.

## Implementation choices
- Identity account extends IdentityUser in Infrastructure.Identity. Use Identity roles Patient/Doctor/Receptionist/Admin. Profiles are separate one-to-one domain entities with unique UserId; no inheritance between business profiles and Identity account. Map user foreign keys in Infrastructure without adding a framework dependency to Domain.
- One ApplicationDbContext model; IDbContextFactory for separate operation contexts, plus correctly scoped Identity store contexts as required. Transactions need one operation context, not one context per individual write. Use Fluent API entity configurations and relational indexes. DTOs are explicitly mapped and entities never serialized directly as API responses.
- REST API: resource-oriented routes, appropriate HTTP codes, ProblemDetails and consistent validation. Propagate CancellationToken through I/O as appropriate. Use pagination, projections and read-only queries for listings.
- Blazor Server: management role checks in navigation AND application services, MudBlazor shared components, responsive/RTL, accessibility, connection and loading states. Never use a circuit-scoped DbContext for concurrent/long-lived operations.
- Application SignalR: target authorized user/clinic/doctor groups, do not broadcast sensitive or unrelated data; emit minimal data-change events after database commit. Implement reconnect and authoritative data refresh. The Blazor circuit itself uses SignalR; application events are separate.
- FCM: server-side push adapter with fake/no-op development adapter when credentials are absent. Durable scheduled notifications and controlled retries via BackgroundService; avoid clinical information in push payloads.
- Gemini REST integration via HttpClient and protected server-side key; tool/function calls restricted to permitted typed backend methods; patient personal information remains local. Do not expose secrets or arbitrary database access. Keep provider adapter independently replaceable.
- Mock payment: backend generates result and validates amount from appointment. Demonstrate fake input or predefined test card without collecting actual card fields. Explicit test-mode UI and simulated status. Keep real payment providers out of scope.
- Use built-in DI, ILogger, options and configuration. Avoid service locator, global mutable state, unnecessary dependencies, custom logging framework, MediatR, AutoMapper and Docker by default.

## Naming standards

| Item | Rule/example |
|---|---|
| Namespace/type | PascalCase, Clinova.Application.Services |
| Interface | I + PascalCase, IAppointmentService |
| Public property/method | PascalCase, ConsultationFee, ConfirmAppointment |
| Asynchronous Task method | ConfirmAppointmentAsync |
| Local variable/parameter | camelCase, patientId |
| Private instance field | _camelCase, _appointmentService |
| Constant / enum/member | PascalCase, MaxRetryCount, AppointmentStatus.CheckedIn |
| Entity and DbSet | Appointment, Appointments |
| Configuration | AppointmentConfiguration |
| Controller | AppointmentsController |
| Request/response | CreateAppointmentRequest, AppointmentResponse |
| Component | AppointmentsTable.razor, AppointmentStatusChip.razor |
| Provider options | GeminiOptions, FirebaseOptions |
| Hub / worker | AppointmentHub, AppointmentReminderService |

Use nullable reference types, clear names, methods with focused purpose, no magic constants, readable formatting and an .editorconfig. Prefer composition and domain behavior to public setters wherever business invariants require it. Reuse UI components only when they represent genuine shared behavior.

## Reference documentation
- Microsoft C# conventions: https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names
- Blazor rendering: https://learn.microsoft.com/aspnet/core/blazor/components/render-modes
- Blazor EF Core: https://learn.microsoft.com/aspnet/core/blazor/blazor-ef-core
- MudBlazor installation: https://mudblazor.com/getting-started/installation
- Gemini API terms: https://ai.google.dev/gemini-api/terms

Verify actual installed SDK, template and compatible package versions before implementation. Do not assume the latest versions or introduce a production dependency without justification.

### MVP account recovery scope

Identity supports registration, sign-in and authenticated password change without email confirmation. No email delivery or password reset endpoints are registered. Email verification and recovery are deferred.
