# Clinova — Codex implementation handoff V1.2

Clinova is an original clinic booking and management system. This repository holds the specification and the implementation: the server and management web in src/Clinova and the patient app in mobile/. All 13 phases are written; see docs/PROGRESS.md for what was verified and docs/LIMITATIONS.md before any real use.

## Files and precedence

- **AGENTS.md** — mandatory engineering standards and rules for Codex.
- **docs/REQUIREMENTS.md** — consolidated functional/non-functional requirements, approved business decisions and exclusions; supersedes the earlier V1.0 SRS where they differ.
- **docs/ARCHITECTURE.md** — single-assembly Clean Architecture-inspired structure, integrations and naming conventions.
- **docs/DATABASE.md** — machine-readable entity dictionary and relationship register, plus database invariants.
- **docs/database/** — presentation PDFs and editable DBML for the same 27-entity logical design. The Identity UserRole join and other Identity infrastructure tables are additional. DBML is illustrative; it is not a validated physical migration.
- **docs/FOLDER_STRUCTURE.md** — root folder, target src/Clinova structure and naming.
- **docs/IMPLEMENTATION_PLAN.md** — all 13 phases, tasks, acceptance gates and unresolved decisions.
- **docs/PROGRESS.md** — status tracker for all 13 phases.
- **START_CODEX.txt** — suggested first request.

Extract these files at the root of a new project/repository (or merge the documentation into an existing repository without overwriting conflicting files). Open the folder with Codex. Give it the request in START_CODEX.txt. Start Phase 01, then approve each phase before continuation. Keep the root AGENTS.md available while implementing.

No API keys, real patient information, or real payment credentials are included. Nothing here deploys a server. Review all generated migrations before using an actual database.

## Local development

Prerequisite: .NET SDK 11.0.101 (global.json permits servicing patches). The single
production project targets net11.0 and uses MudBlazor 9.17.0.

Run from the repository root:

```powershell
dotnet restore Clinova.sln
dotnet build Clinova.sln --no-restore
dotnet run --project src/Clinova/Clinova.csproj --launch-profile https
```

Open https://localhost:7218; trust the local development certificate if needed with
`dotnet dev-certs https --trust`. The HTTP profile uses http://localhost:5145.
GET /api/health is a non-sensitive host liveness endpoint, not a database readiness
check. Use the app bar's "Toggle dark mode" button to verify server interactivity.

appsettings.Development.json points to the ClinovaDb database on LocalDB with
integrated authentication; it contains no password. Never commit credentials.

Program.cs composes the application. Components and Presentation/Controllers are
entry points. Application use cases depend on Domain and on the ports in
Application/Interfaces; Infrastructure implements them. Account and token
handling live in Infrastructure/Identity.

## Phase 03 database setup

Restore the local EF tool with `dotnet tool restore`. Configure
`ConnectionStrings:ClinovaDb` in the Clinova project user secrets or through
the `ConnectionStrings__ClinovaDb` environment variable. Use your own disposable
SQL Server instance and integrated authentication where available. Keep
credentials out of source control.

Apply both migrations (InitialCreate and IncludeCompletedInActiveSlotIndex).
From the repository root, generate a review script with
`dotnet ef migrations script --project src/Clinova`. After reviewing the script
and confirming the target database, run
`dotnet ef database update --project src/Clinova`. The initial migration includes
four roles and synthetic clinic and specialty rows. It does not create accounts
or passwords. The application does not apply migrations automatically.

## Phase 04 authentication configuration

JWT bearer 11.0.1 targets net11.0 and matches ASP.NET Core 11.0.1.
Set Jwt:Key through user secrets or a secure deployment secret. Use at least
32 cryptographically random bytes. Jwt:Issuer and Jwt:Audience have nonsecret
defaults in appsettings.json. Tokens expire after 15 minutes. Patient API and
SignalR require bearer authentication. Management uses Identity cookies and
antiforgery-protected form posts.

Patient login also returns a refresh token (valid 30 days). POST
/api/patient/account/refresh with `{ "refreshToken": "..." }` returns a new pair
and retires the old one. POST /api/patient/account/logout revokes it. Each
patient has one refresh session: signing in elsewhere ends the previous one, as
do a password change and account suspension.

For a fresh disposable development database, apply the migrations first.
Set BootstrapAdmin:Email and BootstrapAdmin:Password in project user secrets,
then explicitly run the following with the Development environment configured.

```powershell
dotnet run --project src/Clinova -- --bootstrap-admin
```

The command rejects non-Development environments and an existing administrator.
Remove the bootstrap password from user secrets after use. No account is created
automatically on startup. No credentials are supplied in source.

Email confirmation and email password recovery are deferred for the MVP. Registration and login work without email confirmation. Authenticated password change requires the current password.

## Patient mobile app (mobile/)

Expo (SDK 58) and React Native, for patients only. Arabic and English.

Start the server on port 5146, then the app on an Android emulator:

```powershell
dotnet run --project src/Clinova --urls http://localhost:5146
```

```powershell
npm --prefix mobile install
```

```powershell
npm --prefix mobile run android
```

The emulator reaches the computer at `http://10.0.2.2:5146`, which is the default. For
another device set `EXPO_PUBLIC_API_URL` in `mobile/.env.local`. Plain HTTP is for local
development only. Expo Go must support SDK 58; Expo offers to update an older one.

Push is simulated: the app registers a `sim-` device token. Real FCM needs a Firebase
project and a development build. iOS needs macOS or a physical device and is untested.

## Clinic assistant

Patients only, from the mobile app. By default an offline model picks the lookup from
keywords and nothing leaves the server. The model only chooses one of four public lookups;
the reply is built from system data and nothing is booked from the chat.

To try Gemini with synthetic data only:

```powershell
dotnet user-secrets set "Assistant:Provider" "Gemini" --project src/Clinova
```

```powershell
dotnet user-secrets set "Assistant:Gemini:ApiKey" "<your key>" --project src/Clinova
```

`Assistant:Gemini:Model` overrides the default model id. Do not send real patient data: the
free tier may use prompts to improve the provider's products, and the keyword filter that
blocks medical or identifying text cannot catch everything.

## Backup and restore

The data lives in two places: the database and the uploaded verification documents in
`src/Clinova/App_Data/verification` (or `VerificationStorage:Directory`). Copy both together.

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -Q "BACKUP DATABASE ClinovaDb TO DISK='D:\Backups\ClinovaDb.bak' WITH INIT, CHECKSUM"
```

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -Q "RESTORE VERIFYONLY FROM DISK='D:\Backups\ClinovaDb.bak' WITH CHECKSUM"
```

Restoring replaces the current database and everything written since the backup is lost.
Stop the application first, then:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -Q "RESTORE DATABASE ClinovaDb FROM DISK='D:\Backups\ClinovaDb.bak' WITH REPLACE, CHECKSUM"
```

The backup folder must exist. Backups contain personal and clinical data: keep them
protected and out of the repository.

## Updating the database

Back up, review `dotnet ef migrations script --idempotent --project src/Clinova`, then run
`dotnet ef database update --project src/Clinova`. To undo a failed update, restore the backup.
