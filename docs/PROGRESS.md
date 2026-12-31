# Clinova development progress

Phases 01–07 are approved (04, 06 and 07 on 2026-12-30). On 2026-12-30 the user asked to
continue through the remaining phases; finished ones are marked Awaiting review. Earlier "awaiting review" and email delivery notes below are historical and superseded.

| Phase | Name | Status | Evidence / notes |
|---|---|---|---|
| 01 | Project Setup & Foundation | Approved | Build and browser/API smoke checks passed. |
| 02 | Entities, Enums & EF Core Configurations | Approved | Build and SQL Server model generation passed. |
| 03 | DbContext, Migrations & Seeding | Approved | Both migrations applied to LocalDB. |
| 04 | Authentication & Authorization | Approved | MVP authentication checks passed on LocalDB. Email verification and recovery deferred. |
| 05 | Clinics, Doctors & Search | Approved | LocalDB workflow and search checks passed. |
| 06 | Scheduling & Appointment Booking | Approved | Booking, queue, follow-up, no-show and closure checks passed on LocalDB. Booking rules approved (IMPLEMENTATION_PLAN.md). |
| 07 | Medical Records & Prescriptions | Approved | Records, prescriptions, revisions, completion and access checks passed on LocalDB. |
| 08 | Payments & Reviews | Awaiting review | Payment, revenue and review checks passed on a test database. |
| 09 | Live refresh & Notifications | Awaiting review | Live update, inbox, reminder and retry checks passed; push is simulated. |
| 10 | MudBlazor Dashboards | Awaiting review | Admin, doctor and receptionist screens walked through in a browser in English and Arabic. |
| 11 | React Native Patient Application | Blocked | Code complete and bundles for Android; not yet run on a device (Expo Go on the emulator is older than the app). |
| 12 | Gemini AI Clinic Assistant | Removed | Removed from the app and the server on 2026-12-30 at the owner's request. |
| 13 | Testing, Polish & Deployment Preparation | Awaiting review | Passed for the server and web; load testing and device run not done. See docs/LIMITATIONS.md. |

Use status: Not started / In progress / Blocked / Awaiting review / Approved. After each phase add a dated record of files changed, build/test commands, actual results, assumptions and open questions. Await review before starting the next phase.


## 2026-12-28 — Phase 01

**What:** Created Clinova.sln and exactly one production project,
src/Clinova/Clinova.csproj, with assembly/root namespace Clinova.
Configured InteractiveServer globally, MudBlazor providers and shared theme layout,
a branded home page, and GET /api/health through a REST controller.

**Why / principles:** One host follows the approved architecture. Program.cs uses
built-in DI/IoC. Thin presentation components and controller preserve SoC. The
shared layout avoids duplicate provider setup (DRY). KISS/YAGNI: no speculative
interfaces, repositories, entities, migrations, extra libraries, or empty layers.
Domain encapsulation and replaceable provider abstractions (OOP/SOLID/OCP) will
be implemented when the corresponding use cases exist.

**Inputs inspected:** AGENTS.md, README.md, every docs/*.md specification, the
DBML, and all pages extracted from both database PDFs. PDF logical design is
not treated as tested SQL. Repository initially contained only these documents;
git status reported that this directory is not a Git repository.

**Versions:** MudBlazor 9.17.0 (NuGet compatibility checked). global.json pins the SDK feature
band with latestPatch roll-forward. No SDK upgrade was performed.

**Changed files:** Clinova.sln, global.json, .editorconfig, .gitignore, README.md,
docs/PROGRESS.md; src/Clinova/Clinova.csproj, Program.cs, appsettings.json,
appsettings.Development.json, Properties/launchSettings.json;
Components/{App,Routes,_Imports}.razor; Components/Pages/{Home,Error,NotFound}.razor;
Components/Layout/MainLayout.razor and .razor.css;
Components/Layout/ReconnectModal.razor, .razor.css and .razor.js;
Presentation/Controllers/HealthController.cs; wwwroot/app.css.
Generated bin/obj and workspace CLI state under .local are ignored.

**Commands and actual evidence:**

- dotnet --list-sdks and dotnet --info: inspected installed SDK/runtime.
- dotnet new blazor -n Clinova -o src/Clinova --interactivity Server --all-interactive --empty --no-restore: succeeded.
- dotnet new sln -n Clinova --format sln; dotnet sln Clinova.sln add src/Clinova/Clinova.csproj: succeeded.
- dotnet add ... package MudBlazor --version 9.17.0: initial restore failed due to sandbox DNS; explicit PackageReference added.
- dotnet restore Clinova.sln --disable-parallel: passed with elevated network access.
- dotnet build Clinova.sln --no-restore --disable-build-servers: passed, 0 warnings, 0 errors after fixing MudText's HtmlTag parameter.
- Ran compiled Clinova.dll with Development environment, content root src/Clinova and http://localhost:5145: started successfully outside sandbox key-store restriction.
- Headless Edge / Playwright: title Clinova Dashboard; Clinova heading rendered;
  theme button changed computed paper background from rgb(255, 255, 255) to
  rgb(55, 55, 64); no page errors.
- Same browser API request: HTTP 200, {"application":"Clinova","status":"Healthy"}.
- rg --files filtered for csproj: only src/Clinova/Clinova.csproj.
- No test project introduced; targeted runtime smoke checks cover this foundation.

**Environment limitations:** Sandbox telemetry registry access required
DOTNET_CLI_TELEMETRY_OPTOUT=1 and DOTNET_CLI_HOME=D:\Clinova\.local.
Package restore, runtime user-profile data-protection keys, and Edge launch
needed execution outside the sandbox. HTTPS trust was not browser-tested; runtime
smoke checks used localhost HTTP. SQL Server, migrations, mobile and providers
were not configured or tested in Phase 01. No credentials or patient data added.

**Next:** Await explicit Phase 01 approval before Phase 02. All 13 phases remain
in the approved plan; no later phase has started.


## Phase 02 — Domain and mappings

**What:** Added domain entities and enums, ApplicationUser, and individual EF
Core configurations under src/Clinova/Domain and
src/Clinova/Infrastructure/Persistence/Configurations. Updated Clinova.csproj
with Microsoft.EntityFrameworkCore.SqlServer and
Microsoft.AspNetCore.Identity.EntityFrameworkCore. Updated this tracker.

**Why and how:** Domain types use private setters and constructors. Appointment
encapsulates check-in, consultation start and completion checks. Infrastructure
maps foreign keys, unique and filtered indexes, row versions, decimal precision,
and check constraints. Identity remains separate from business profiles.
This preserves separation of concerns and the single assembly design.
The approved Gender, VerificationDocumentType and NotificationType values were
implemented. Enum values start at 1. SQL string lengths are provisional physical
mapping choices, including 200 characters for indexed location and audit fields.

**Verification:** dotnet restore Clinova.sln --disable-parallel succeeded.
dotnet build Clinova.sln --no-restore --disable-build-servers passed with
0 warnings and 0 errors. A temporary IdentityDbContext using the SQL Server
provider applied all configurations and generated a create script offline.
EF reported 32 entity types including Identity infrastructure, 44 foreign keys
and 53 indexes. Reviewed generated foreign keys, unique indexes, filtered
indexes, checks, composite slot relationship and indexed string lengths.
The temporary validation context and command were removed after verification.
Final build passed again.

**Limits:** No SQL Server connection or migration was used. Database execution,
transaction concurrency and complete service authorization require later phases.
The permanent context, factory registration, migrations and seeds remain Phase 03.
No additional production project was created.

**Next:** Await Phase 02 review before Phase 03.


## Phase 03 — Persistence foundation

**What:** Added ApplicationDbContext, runtime DbContext factory and Identity
store registration, a design-time factory, deterministic role and synthetic
clinic/specialty seeds, and the InitialCreate migration and snapshot.
Added EF Design and local dotnet-ef tooling. Updated run instructions.

**Why and how:** Infrastructure owns EF and Identity. Built-in DI provides
short-lived contexts for business operations. The design-time factory supports
migration tooling independently of web startup. Seed IDs and timestamps are
stable so model snapshots do not change on every build. No passwords are seeded.
This follows SoC, DI, KISS and DRY. Provider abstractions remain focused on
actual use cases as later phases require them.

**Files:** Clinova.csproj, Program.cs, .config/dotnet-tools.json,
Infrastructure/Persistence/ApplicationDbContext.cs,
ApplicationDbContextFactory.cs, Seeding/FoundationSeed.cs,
Migrations/20261228142754_InitialCreate.cs and its designer,
Migrations/ApplicationDbContextModelSnapshot.cs, README.md and this tracker.

**Verification:** dotnet restore and dotnet tool restore succeeded.
dotnet ef migrations add InitialCreate succeeded. dotnet build Clinova.sln
--no-restore --disable-build-servers passed with 0 warnings and 0 errors.
dotnet ef migrations script generated SQL after rebuilding the migration.
Reviewed filtered active slot and queue uniqueness, profile and clinical
uniqueness, revision indexes, composite slot FK, checks, delete behavior and
seed inserts. dotnet ef migrations has-pending-model-changes reported no changes.
Host started and /api/health returned Clinova Healthy.

**Blocker:** sqlcmd -S localhost -E -C -l 3 failed with a connection timeout.
No accessible disposable SQL Server was identified. Migration application,
table creation and runtime constraint behavior remain unverified. No database
was modified. Configure an authorized disposable SQL Server before applying
and testing the migration.

**Next:** Review Phase 03 with the database verification limitation recorded.
Phase 04 has not started.


## Phase 04 — Authentication and authorization

**What:** Added Identity cookie management sign-in, patient JWT issuance and
validation, patient and doctor registration, account profile/password changes,
admin account activation and receptionist creation, a patient SignalR endpoint,
rate limiting and a development-only administrator bootstrap command.
Password reset uses Identity token generation and validation with an unavailable
delivery adapter until an approved provider is configured.

**Why and how:** AccountService centralizes account operations and checks admin
authorization against current stored roles. Identity handles password hashing,
lockout and security stamps. JWT validation checks signature, issuer, audience,
expiry, active account, security stamp and current roles. Cookie form posts
require antiforgery tokens. Built-in DI wires the reset delivery abstraction.
No signing key or bootstrap credentials are committed.

**Dependencies:** Microsoft.AspNetCore.Authentication.JwtBearer was added. Microsoft.Bcl.Cryptography
was already transitive. Its direct version override resolves GHSA-jhxf-6qff-p2jg reported for 10.0.2.
The patched version matches the target runtime.

**Files:** Clinova.csproj, Program.cs, appsettings.json,
Application/Interfaces/IPasswordResetDelivery.cs,
Application/Services/{AccountService,TokenService}.cs,
Infrastructure/Identity/{DevelopmentAdminBootstrap,UnavailablePasswordResetDelivery}.cs,
Presentation/Controllers/{PatientAccountController,ManagementAccountController}.cs,
Presentation/Hubs/PatientHub.cs, Components/Pages/{Login,RegisterDoctor,Home}.razor,
Components/Routes.razor, Components/_Imports.razor, README.md and this tracker.

**Verification passed:** Build with --no-restore --disable-build-servers returned
0 warnings and 0 errors. NuGet list package --vulnerable --include-transitive
--no-restore reported no vulnerable packages from configured sources.
Production bootstrap execution rejected the command before database access.
HTTP smoke checks returned 401 for missing and invalid patient tokens and
unauthenticated SignalR negotiation, 400 for a missing login CSRF token,
302 for anonymous receptionist creation, and 200 for the login page.
A valid CSRF token with empty credentials redirected to login failure.
Reset requests returned 503 with delivery unavailable.

**Blocked:** sqlcmd to localhost still timed out. No real accounts were created.
Successful registration, login, JWT issuance and validation against stored
users, role/resource matrix, suspension, security stamp invalidation, password
change/reset and bootstrap transaction tests require a disposable SQL Server.
End-to-end password reset also requires an approved delivery provider.
No database-backed tests are marked passed. Phase 04 remains blocked pending
these checks and review. Phase 05 has not started.


## LocalDB verification update

Configured only appsettings.Development.json to use
`(localdb)\MSSQLLocalDB` and database `ClinovaDb`. Updated the design-time
factory to read the selected environment settings. Applied InitialCreate with
`dotnet ef database update --project src/Clinova --no-build`.
Migration history contains InitialCreate. Verified 4 roles, 1 synthetic clinic
and 2 specialties. Production configuration was unchanged.

A temporary local HTTP verification script exercised real Identity stores.
Patient registration and duplicate rejection, doctor registration, doctor,
receptionist and admin cookie login, admin receptionist creation, role denial
for doctor and receptionist, cookie rejection by patient API, patient JWT
access and SignalR negotiation all passed. Password change invalidated the old
JWT. Suspension blocked both login and existing JWT access. Invalid reset token
was rejected. A temporary development-only verification command also confirmed
a valid Identity reset token works once and replay fails. Temporary command
was removed. SQL query confirmed zero synthetic verification accounts remain.

Runtime testing exposed record validation metadata and shared rate limit
issues. Corrected the request annotations and partitioned account limits by
endpoint and IP. Rebuilt with 0 warnings and 0 errors.

Password reset delivery is still unconfigured and returns 503. Token generation
and validation passed locally, but delivery and the full user reset journey
remain blocked until an approved delivery provider is configured. No external
messages were sent. Phase 05 has not started.


## Phase 05 — Clinics, doctors and search

Added ClinicCatalogService, the catalog controller, protected document storage
and domain state methods for clinics, specialties, doctors and receptionists.
Program.cs registers the service and storage port. Document files are stored
outside wwwroot under App_Data/verification by default. Configure
VerificationStorage:Directory for a protected deployment location.

The service checks current roles and account activity, projects public search
results, and uses transactions for transfers and clinic changes. Verification
creates an in-app notification. File uploads have a 5 MB limit and PDF, PNG
and JPEG signature checks. Deployment storage permissions and malware scanning
need operational review before production use.

Build passed with 0 warnings and errors. LocalDB HTTP checks passed for
document upload and admin download, pending doctor hiding, rejection and
resubmission, approval, search filters, clinic and specialty creation,
working hour overlap rejection, transfer and hour change rejection with a
future booking, and role restrictions. Temporary accounts, clinics,
specialties, sessions and documents were cleaned up. Search SQL translation
was corrected after an initial failed smoke check. No schema migration was
needed. Scheduling and booking remain Phase 06.

## 2026-12-29 — Phase 06

**What:** Added weekly templates, dated sessions, exceptions, fixed slots,
queue capacity, availability, booking, cancellation, fixed rescheduling,
check-in, consultation start and scoped booking/queue queries. Added patient JWT
and management cookie controllers. Updated domain behavior and registered
SchedulingService.

**Why:** Shared application rules keep web and mobile entry points consistent.
Domain methods enforce state transitions; authorization checks current roles
and ownership inside the service.

**How:** Scheduling writes use short-lived EF contexts and SQL Server
transactions with a transaction-scoped application lock. This serializes
scheduling mutations across hosts sharing the database, including overlap and
capacity checks. The coarse lock favors correctness and simplicity; production
throughput has not been measured. Booking stores the fee and uses per-user
idempotency keys. Queue numbers increase without reuse. Controllers delegate
to the service; no new projects or packages were added. Completion remains
unavailable until the medical record workflow in Phase 07.

**Files:** src/Clinova/Application/Services/SchedulingService.cs,
src/Clinova/Presentation/Controllers/PatientBookingController.cs,
src/Clinova/Presentation/Controllers/ManagementSchedulingController.cs,
src/Clinova/Domain/Entities/{Appointment,DoctorSchedule,WorkingSession}.cs,
src/Clinova/Application/Services/ClinicCatalogService.cs, src/Clinova/Program.cs,
and this file. A local ignored verification script was also used.

**Verification:** dotnet build src/Clinova/Clinova.csproj --no-restore
--disable-build-servers passed with 0 warnings and 0 errors. Local HTTP
verification against ClinovaDb passed template overlap rejection, concurrent
last fixed slot and last queue place (one success each), identical and changed
booking retries, cancellation and slot reuse, fixed reschedule and retry,
reserved key rejection, check-in and start, and invalid state rejection.
SQL queries confirmed zero synthetic verification users and clinics remain.
No migration was needed.

**Remaining:** Manual no-show, queue rescheduling and follow-up booking require
the open policy decisions in IMPLEMENTATION_PLAN.md. Queue/fixed overlap and
session ending behavior also remain undecided. No completion endpoint or
session ending bypass has been exposed. Authorization and policy tests remain
for those workflows. Phase 07 has not started.
## 2026-12-29 — Phase 04 and 06 follow-up

What changed
- Added an SMTP password reset delivery adapter using TLS. Configure PasswordReset:Smtp:Host and Sender through secure configuration. Port defaults to 587. Username and Password are optional for authenticated SMTP. Store secrets outside source control.
- Added manual no-show, follow-up booking, queue rescheduling, overlap checks and explicit session closure. Follow-ups use current doctor settings and allow one active follow-up per completed new consultation. Queue no-shows consume capacity. Checked-in patients retain original queue priority. Session closure requires all bookings to be resolved.
- Updated scheduling controllers, service, domain methods, account service and Program.cs.

Why and how
- Reset tokens use Identity validation and are delivered through the configured adapter. Delivery failures return a generic response to avoid revealing account existence.
- Scheduling uses the existing transaction lock and role checks. Fee snapshots and idempotency remain in place.

Verification
- dotnet build src/Clinova/Clinova.csproj --no-restore --disable-build-servers passed with 0 warnings and 0 errors.
- LocalDB HTTP checks passed concurrent booking, queue rescheduling, cancellation, fixed rescheduling, retry, future no-show rejection and incomplete follow-up rejection.
- Actual SMTP delivery remains unverified because no SMTP service credentials or destination were supplied. Positive follow-up and no-show paths and session closure still need targeted verification. Medical record completion remains in Phase 07.
## Phase 04 — MVP authentication scope update

What changed
- Removed SMTP, reset delivery abstraction, reset endpoints and Identity default token providers.
- Explicitly disabled confirmation requirements. Authenticated password change remains available for patients and management.
- Updated requirements, architecture, implementation plan and README.

Why and how
- Email recovery and verification are outside the MVP. Identity still hashes and validates passwords and manages authentication. No reset tokens are generated, returned or logged by the application recovery flow.

Verification
- dotnet build src/Clinova/Clinova.csproj --no-restore --disable-build-servers passed with 0 warnings and 0 errors.
- LocalDB authentication checks passed patient and doctor registration, login, role restrictions, bearer access, SignalR negotiation, password change, rejection of an incorrect current password, old token invalidation and suspension.
- Removed recovery POST routes returned 405 through the application fallback. No recovery controller actions remain.
## 2026-12-29 — Review fixes for Phases 02–06

What changed
- Booking rules: check-in and start only on the session date; rescheduling keeps the
  agreed fee with the same doctor; follow-up visit date must be inside the window.
- Layering: use cases depend on IClinovaDbContext/IClinovaDbContextFactory instead
  of Infrastructure. AccountService and TokenService moved to Infrastructure/Identity.
- Audit entries for bookings, sessions, clinic/specialty changes, doctor review and
  transfer, receptionist creation/assignment and account activation.
- Admin user list (GET /api/catalog/admin/users), doctor photo upload and public photo,
  qualifications and experience in doctor search.
- Patient refresh tokens (rotation and logout) stored hashed in the Identity token table.
- Database conflicts return 409 and lock/deadlock/connection failures 503.
- Constructor guards on Clinic, Payment and Review. TimeProvider in SchedulingService.
- Migration IncludeCompletedInActiveSlotIndex, applied to LocalDB ClinovaDb.

Verification
- dotnet build Clinova.sln: 0 warnings, 0 errors, including the new migration.
- .local/verify-scheduling.ps1 passed, including same-day check-in/start, early
  check-in rejection, fee preservation, follow-up window, no-show, session closure,
  admin user list, photo, refresh rotation/logout and audit actions. Completed status
  was set by SQL because completion arrives in Phase 07.
- .local/verify-auth.ps1 and verify-catalog.ps1 passed. Two obsolete password-reset
  checks were removed from the catalog script.
- Synthetic users and appointments were cleaned up.
- Not exercised: the 409/503 database error mapping, refresh rejection after password
  change or suspension, concurrent refresh, and the new domain guards.

Remaining
- Approve the provisional Phase 06 rules.
- No Git repository and no test project (a test project needs approval). The scripts
  in .local/ are ignored by .gitignore.
- Management pages for the new admin and photo endpoints belong to Phase 10.

## Phase 06 — Approved reschedule rules

- Rescheduling stays with the same doctor (patients and staff) and keeps the agreed fee.
- A patient cannot reschedule a queue booking after check-in; staff still can.
- Build passed with 0 warnings and 0 errors. verify-scheduling.ps1 passed, including
  both new rejections. Synthetic data was cleaned up. The staff path after check-in
  was not exercised.
- Still awaiting approval: the other provisional rules in IMPLEMENTATION_PLAN.md.

## 2026-12-30 — Phase 07: Medical records and prescriptions

What changed
- MedicalRecordService with management (/api/management/records) and patient
  (/api/patient/records) endpoints; POST bookings/{id}/complete requires a record.
- Prescriptions need at least one item. Edits keep previous versions and require the
  version last read (expectedVersion, starting at 1).
- A prescription adds an in-app notification without clinical content.
- Audit entries for record and prescription writes, completion, and every doctor read
  of a patient's records. No migration was needed.

Rules chosen by the user
- A doctor with a Confirmed, CheckedIn, InConsultation or Completed booking for the
  patient reads all completed records. No consent step; MedicalAccessConsent is unused.
- The patient sees every field once the visit is completed.
- The treating doctor may edit at any time.

Known risk
- Doctors and receptionists can create a booking for any patient ID, so a doctor can
  obtain record access without the patient acting. Reads are audited, not prevented.

Verification
- Build: 0 warnings, 0 errors. .local/verify-scheduling.ps1 passed, including
  completion, draft hiding, stale edits, revision history, and access denial for
  admin, patient token on management routes and unrelated doctors. Data cleaned up.
- Not exercised: receptionist denial on record routes and paging. The patient route takes no
  patient ID.

Deferred
- Printing/PDF download belongs to the management pages (Phase 10) and mobile app
  (Phase 11).

## 2026-12-30 — Code principles review and refactor

No intended behavior change.
- Split SchedulingService into ScheduleService, BookingService and VisitService, and
  ClinicCatalogService into DoctorSearchService, DoctorProfileService and
  ClinicAdministrationService.
- Controllers use IAccountService and no longer reference Infrastructure or Identity.
- One place each for actor checks, Egypt time, released appointment statuses and the
  follow-up window. TimeProvider is injected where services read the time.
- Typed responses replace anonymous objects for the admin catalog and own schedule.
- ReserveAsync split into focused methods; two overlap queries merged into one.
- ApiExceptionFilter moved to its own file; file store renamed IProtectedFileStore.

Verification: build 0 warnings, 0 errors. verify-auth, verify-catalog and
verify-scheduling passed, with added checks for overlapping queue and fixed bookings,
the admin catalog and own schedule. The queue position endpoint has no check.

Accepted tradeoffs
- Application uses EF Core abstractions (DbSet, queries) behind IClinovaDbContext.
- Account registration rules live in the Identity adapter.
- Several entities are data holders; multi-entity rules live in application services.
- No unit test project; checks are local end-to-end scripts outside Git.

## 2026-12-30 — Project-wide cleanup

No intended behavior change. All 67 controller endpoints keep the same method, route,
effective roles, antiforgery, rate limit, size limit and cache settings (compared before
and after).
- Controllers split by audience and responsibility, one per file.
- Services split: sessions apart from schedules; prescriptions and record reading apart
  from records; clinic setup, doctor approval and staff apart from each other; doctor
  files apart from the profile.
- Account contract split into IRegistrationService, ISignInService and IAccountService;
  refresh tokens have their own store.
- Contracts moved to Application/DTOs, shared rules to Application/Common, and dependency
  registration to Extensions. Program.cs only composes the application.

Verification: build 0 warnings, 0 errors; no pending model changes. verify-auth,
verify-catalog, verify-scheduling and the new verify-remaining passed on LocalDB.
verify-remaining covers the 17 endpoints no earlier script called, including the queue
position, receptionist denial on records and record paging. Every endpoint returned a
successful status at least once. Synthetic data was cleaned up.

## 2026-12-30 — Phase 08: Payments and reviews

What changed
- At-clinic cash/card recording by the doctor or clinic receptionist; simulated online
  payment for patients through IPaymentGateway (MockPaymentGateway, tokens
  `mock-approved` and `mock-declined`; anything else is refused).
- Payment history, per-appointment status, and a revenue report scoped to the actor
  that keeps simulated money apart.
- Reviews by the attending patient, public list per doctor, admin hide/restore.
- Payment and Review now own their rules. No migration was needed.

Provisional rules (please confirm)
- The amount is always the booking fee; no partial payments or refunds.
- A successful payment moves with a rescheduled booking.
- Cancelling a paid booking keeps the payment on record, still counted as received.

Known limit
- The mock charge runs inside the scheduling transaction. A real provider needs two
  steps: save a pending attempt, charge outside the lock, then confirm.

Verification: build 0 warnings, 0 errors; no pending model changes.
.local/verify-payments.ps1 passed against the disposable ClinovaDb_Test database.
Completed visit status for the review checks was set by SQL.

## 2026-12-30 — Phase 09: SignalR and notifications

What changed
- After each committed booking, visit, payment, session or prescription change, the
  people concerned get a "changed" message with ids only; clients refetch through the
  API. Patients use /hubs/patient; management screens use the in-process LiveFeed.
- In-app notifications for patients, doctors and reception with unread count and read
  state; device token registration; patient queue place endpoint.
- NotificationWorker sends due pushes and reminders, retrying up to five times.
- No migration was needed.

Provisional rules (please confirm)
- Reminders go 24 hours before the visit; later bookings get none.
- In a queue, the next checked-in patient is told when a consultation starts.

Not done: real FCM delivery. MockPushSender stands in until test credentials exist.

Verification: build 0 warnings, 0 errors. .local/run-regression.ps1 passed all six
scripts (auth, catalog, scheduling, remaining, payments, notifications) on
ClinovaDb_Test.

## 2026-12-30 — Phase 10: Management web screens

What changed
- Screens for the three management roles: dashboard, appointments (booking, check-in,
  consultation, payment, cancel, reschedule, session closing), medical record and
  prescriptions, patient history, doctor schedule and profile, doctor verification,
  clinics and specialties, users and staff, reviews, reports, notifications, account.
- Arabic and English with right-to-left layout (Resources/SharedText.ar.resx), light and
  dark theme, an access-denied page.
- Components call application services directly; AppointmentBoardService and
  StatisticsService were added for the screens. No migration was needed.

Fixed during the browser walkthrough
- The appointment list failed because the query filtered after projecting.
- Error popups could show library messages; only application messages are shown now.

Verification: build 0 warnings, 0 errors; no pending model changes;
.local/run-regression.ps1 passed all six scripts. Browser walkthrough on ClinovaDb_Test
with synthetic accounts: receptionist (check-in, cash payment, booking conflict message),
doctor (consultation, record, prescription, completion, history, weekly time, profile,
notifications), admin (dashboard, verification refusal without a document, clinics,
staff, reviews, reports, account).

Not exercised in the browser: rescheduling and cancellation dialogs, follow-up booking,
file uploads, clinic/specialty/receptionist editing, review hiding with data, dark mode,
phone-width layout, the doctor registration form. Dates print as yyyy-MM-dd and names,
specialties and clinic names show as stored (not translated).

## 2026-12-30 — Phase 11: Patient mobile app

What changed
- mobile/: Expo SDK 58 app with sign-in and registration, doctor search, fixed and queue
  booking, reschedule, follow-up, cancel, queue place, demo payment and history, medical
  records, prescription printing, reviews, notifications, account, Arabic/English with
  right-to-left layout, live refresh over SignalR, and a placeholder assistant screen.
- Tokens are kept in secure storage and renewed once on expiry.
- Server: GET /api/patient/appointments, GET /api/patient/account/profile, and refusals
  now carry the reason (Arabic when the app asks for it).
- Dependencies (mobile only): expo, expo-router, expo-secure-store, expo-localization,
  expo-print, @microsoft/signalr and their Expo peers.

Verification
- `npx tsc --noEmit` passed; `npx expo export --platform android` produced a bundle.
- .local/verify-mobile.ps1 passed: every field the app reads, patient isolation and the
  Arabic refusal. Server build 0 warnings, 0 errors.

Not verified or not done
- No screen has run on a device. Expo Go 57 is installed on the emulator; the app needs 58.
- Real FCM push (no Firebase project); push is simulated on both sides.
- iOS.
- npm reports moderate advisories in Expo's own build tooling.

## 2026-12-30 — Phase 12: AI clinic assistant

What changed
- /api/patient/assistant: ask, list, read and delete own conversations; ten questions a
  minute per patient. Chat screen with history in the mobile app.
- IAssistantModel picks one of four public lookups (doctors, specialties, clinics, help).
  FakeAssistantModel is the default; GeminiAssistantModel (generateContent over HttpClient)
  is used only when configured. Existing Conversation tables; no migration.
- Checked on the server before any provider: identifiers are removed and not stored,
  medical questions are refused, appointment questions are answered locally.
- Booking from the chat opens the normal booking screen, which is the confirmation.

Verification
- .local/run-regression.ps1 passed all eight scripts, including verify-assistant.ps1
  (refusals, isolation between patients, history, deletion, rate limit, Arabic).
- .local/check-assistant: policy cases and the Gemini adapter against a stub response.
- Mobile type check and Android bundle passed.

Limits
- No Gemini key: the real service, its model id and quota behaviour are unverified.
- Keyword checks are not complete protection. Offline understanding is basic.
- The chat screen has not run on a device (see Phase 11).

## 2026-12-30 — Phase 13: polish and deployment preparation

Gaps found and closed
- Discovery filters (governorate, area, clinic, fee, rating, availability) and the
  earliest-appointment sort were missing from the patient app.
- Doctors could not read their reviews on the web.
- The action menu stayed open behind its dialog.
- Unknown addresses showed an empty 404; they now show a translated screen. API and hub
  responses keep their plain status.
- Doctor registration gave raw JSON on failure and no message on success.
- Added nosniff and same-origin referrer headers, the assistant's usage guidance,
  backup/restore and update steps in README and docs/LIMITATIONS.md.

Verification
- Build: 0 warnings, 0 errors. Mobile type check and Android bundle passed.
- The eight verification scripts passed, verify-mobile.ps1 after adding filter,
  not-found, header and API-status checks.
- Browser, on the disposable ClinovaDb_Test: reschedule, cancel, registration success and
  failure, document upload and submission, clinic edit, new specialty, review hiding,
  not-found page, doctor reviews, Arabic dark mode at phone width.
- Backup, verify and restore of the test database: row and migration counts matched.

Not done
- Load or performance testing (no agreed load), deployment, device run, real providers.
- Not exercised in the browser: follow-up booking, receptionist editing.

## 2026-12-30 — Visual redesign (web and patient app)

What
- Both apps follow the Figma colours and layouts (primary #087F8C, tint #E0F5F3).
- Web: teal sidebar shell with the signed-in user, overview dashboard (totals, today's
  appointments, live queue, seven-day activity, upcoming session, pending doctors),
  split sign-in page, entrance, hover and count-up animations, dark mode kept.
- Patient app: welcome and home screens; tabs are now Home, Explore, Bookings, Assistant
  and Profile; records, notifications and payments open from Profile; upcoming/history
  switch; booking is confirmed with a second tap and ends on a success screen.

How
- Colours live in ClinovaTheme.cs (web) and components/theme.ts (mobile).
- Motion uses CSS and React Native's Animated API; no new dependency. Both respect the
  reduce-motion setting.
- One new application method, StatisticsService.DailyAsync, scoped like the reports.

Verification
- Build: 0 warnings, 0 errors. Mobile type check and Android bundle passed.
- The eight verification scripts passed.
- Browser, on ClinovaDb_Test: sign-in in Arabic and English, doctor and admin overview,
  appointments and its action menu, clinics, users, reports, dark mode, phone width.

Not done
- The redesigned patient app has not been seen on a device or emulator.

## UI cleanup (2026-12-30)

What: one look for every management page, and a clearer empty state in the patient app.
Why: tables had no headers, filters and buttons floated loose, and pages did not look alike.
How: shared parts (DataCard, PersonCell, Pill, Pager, stat card icons, loading and empty states),
styles in wwwroot/components.css, outlined compact fields, navigation icons, Arabic texts for
the new strings, and EmptyState in the patient app. No business rule or dependency changed.

Verification
- Web compile: 0 warnings, 0 errors. Patient app type check passed.
- Not run, not looked at in a browser or on a device, and no verification scripts, as requested.

## Demo data (2026-12-30)

What: a `--seed-demo` command that fills the development database.
Why: the screens and the patient app need clinics, doctors, sessions and patients to show.
How: DemoData holds invented people and places; DemoDataSeeder adds them through the existing
registration, clinic, schedule and session services. Development only; the password comes from
configuration and is not in git.

Verification
- Compile: 0 warnings, 0 errors. The command finished with exit code 0 on ClinovaDb.
- The running API lists the 10 new doctors and 4 new clinics, each doctor with open sessions.
- Signing in with a demo account was not tried.

## Dark mode is remembered (2026-12-30)

What: the web app keeps the light or dark choice after a refresh.
Why: the choice lived only in the page, so every reload returned to light.
How: theme.js saves a cookie on toggle; ThemePreference reads it in App.razor, which hands it to
the layout, so the server renders the right theme from the first paint.

Verification
- Compile: 0 warnings, 0 errors.
- On a temporary local instance, signed in as a demo doctor: dark mode stayed after a reload.

## Live connection sign-in (2026-12-30)

What: the patient app no longer fails the live connection with 401.
Why: access tokens last 15 minutes; requests renewed them, the SignalR connection did not.
How: ApiClient.liveAccessToken makes one signed-in request, which renews an expired token, before
SignalR connects or reconnects. SignalR errors are no longer shown as red screens.

Verification
- Type check passed. The hub accepts a fresh demo patient token (200) and rejects a bad one (401).
- Not tried on the phone, and not with a token that had expired.

## Live updates removed from the patient app (2026-12-30)

What: the patient app no longer connects to SignalR. This replaces the previous entry.
Why: the user asked for it. It departs from the SignalR rule for mobile in AGENTS.md.
How: LiveContext and @microsoft/signalr are gone. Screens read data when shown, on pull to
refresh and when the app returns to the front. The server hub /hubs/patient is still there, unused.

Verification
- Type check passed and Expo built the iOS bundle without SignalR.
- Not tried on the phone.

## Queue place refresh (2026-12-30)

What: the queue card reads the place again every 30 seconds while the appointment is open.
Why: without live updates the number only changed on pull to refresh.
How: a timer that runs while the screen has focus; a changed status reloads the appointment.

Verification
- Type check passed and Expo built the iOS bundle.
- Not tried on the phone or with a real queue.

## Assistant removed from the patient app (2026-12-30)

What: the patient app no longer has the clinic assistant tab.
Why: the user asked for it.
How: the tab, its screen, features/assistant, its types and texts are gone. The server side
(assistant endpoints, model adapters and conversation tables) is unchanged and unused by the app.

Verification
- Type check passed and Expo built the iOS bundle without the assistant.
- Not tried on the phone.

## Assistant removed from the server (2026-12-30)

What: the clinic assistant is gone from the server too. This replaces the previous entry and
ends Phase 12.
Why: the user asked for it, knowing the saved conversations would be deleted.
How: services, model adapters, controller, rate limit, entities and README section removed.
Migration RemoveAssistant drops ChatMessages and Conversations. Older planning documents and
the business presentation still describe the assistant.

Verification
- Build: 0 warnings, 0 errors. Migration applied to ClinovaDb (1 conversation, 6 messages lost).
- The restarted server answers, and the assistant addresses no longer exist.

## Target framework moved to .NET 10 (2026-12-30)

What: the project targets .NET 10. Microsoft packages and dotnet-ef are 10.0.16. Earlier phases
were built before this move; the checks below repeat them on .NET 10.
Why: the user asked for .NET 10.
How: retargeted the project, replaced the BasePath component with a base element, and removed
the LastMigrationId property from the EF snapshot. global.json pins the .NET 10 SDK
(10.0.100 or a newer 10.0 feature band); SDK 10.0.405 is installed.

Verification
- Build: 0 warnings, 0 errors. EF reports no model changes since the last migration.
- .local/run-regression.ps1 on the disposable test database: auth, catalog, scheduling,
  remaining, payments, notifications and mobile all exit 0.
- Development server: health, doctor list and demo doctor sign-in with the overview page work.

Built from clean with SDK 10.0.405 (0 warnings, 0 errors); the regression scripts all exit 0 with it.
.NET 11 is still on the development machine: Visual Studio 2026 installed it and manages it.

## Dark mode on the sign-in pages (2026-12-30)

What: sign-in, doctor registration and the other public pages follow the saved light or dark
choice and have their own toggle. This replaces the earlier note that these pages stay light.
How: PublicLayout reads the same cookie as the management layout. These pages are not
interactive, so the toggle saves the choice in theme.js and reloads the page.

Verification
- Server rebuilt and started; the sign-in page renders the dark palette with the dark cookie and
  the light one without it. In the browser the toggle switches both ways and registration is dark.

## Mobile form redesign (2026-12-30)

What: new input design in the patient app (label above, icon, focus colour, show/hide password),
registration and sign-in laid out in cards, first and last name side by side, dashes added to the
birth date while typing, a password hint that turns green, and boxed error messages.
How: Field and ActionMessage carry the design, so the other forms follow it.

Verification
- TypeScript check passes. Registration viewed in the Expo web preview at phone width, light and
  dark; typing the date and the password behaves as described. Sign-in viewed in light.
  Not checked on a device or in Arabic.

## Patient app: doctor list and profile redesign (2026-12-30)

What: the doctor list and doctor profile follow the layout the owner shared, in Clinova colours.
List: area picker, search, sort and filter buttons, and a card with photo, stars, facts,
availability and a Book button. Profile: header, fees and clinic, three days side by side with a
Book button, a folding About section and the reviews summary. DayStrip.tsx was replaced by
DayColumns.tsx.
How: the public doctor search now also returns the clinic address and the number of visible
reviews (no database change). Waiting time, clinic photos, sub-specialties, clinic and assistant
ratings, map and favourites were left out: the system does not hold that data.

Verification
- TypeScript check passes; the server builds and runs. In the Expo web preview at phone width the
  list was viewed in light and dark, and the profile in light; picking a day shows its session.
  No booking was made. The reviews block was not seen: no doctor on screen had reviews.
  Not checked on a device or in Arabic.

## Test doctor photos (2026-12-30)

What: every test doctor has an illustrated profile photo (drawings, not real people).
How: .local/draw-doctor-photos.ps1 draws them; --seed-demo now uploads the drawing named after
each doctor that has none (DemoPhotoSeeder, folder from DemoData:PhotoFolder), through the same
use case as a normal upload. One hand-uploaded test photo was replaced; its file is kept in
App_Data/verification.

Verification
- The seed ran with exit 0 and the public photo endpoint answers for all eleven doctors.

## Own profile photo (2026-12-30)

What: doctors (web) and patients (mobile) choose their own profile photo from their device.
How: ProfilePhotoService holds the upload for both roles (moved out of DoctorFileService).
Patients use GET/POST api/patient/account/photo, the web shows the own photo from account/photo
in the side menu and in a new card on the doctor profile page. The app uses expo-image-picker
(added with the owner's approval) and expo-file-system (part of Expo, now listed).

Verification
- Server build and TypeScript check pass. On a test port the patient upload answered 204, the
  photo came back, a non-picture was refused (400) and no token gave 401; the test photo was
  removed afterwards. In the browser the demo doctor uploaded a photo on the profile page.
  The mobile screen and picking a picture were not tried on a device or in the web preview.

## Twelve-hour times, birth date picker and demo visits (2026-12-30)

What: the app shows times as 5:00 PM; the birth date is chosen from lists instead of typed;
`--seed-demo` now adds past visits with reviews and one coming booking per demo doctor.
How: format.ts time(); components/DateField.tsx and WheelColumn.tsx (no new package);
DemoVisitSeeder runs the application use cases with a clock set back. In the development
database the test specialty "3zam" and the zero-fee doctor account were deactivated, not deleted.

Verification
- TypeScript check and server build pass; the seed ran (30 completed visits, 30 reviews, 9 coming
  bookings) and the public list shows 10 doctors, all rated. The date picker was tried in the web
  preview. The twelve-hour times were not looked at on screen, and nothing on a device.

## Doctor application details (2026-12-30)

What: the administrator opens a doctor card to read the whole application (photo, email,
specialty, details) and each uploaded document on the page, then approves or rejects from there.
How: DoctorApprovalService.GetApplicationAsync, DoctorReviewDialog, an admin-only doctor photo
at account/photo/doctor/{id}. Verification documents are now served inline instead of as a
download so that PDFs show inside the dialog.

Verification
- Build passes. On the test database a synthetic doctor registered with a PNG and a PDF; the
  administrator saw the details, both documents and the photo, and approved with a clinic.
  Reject and the Arabic screen were not tried.

## Doctor photos everywhere (2026-12-30)

What: a doctor's photo now shows wherever the doctor is listed, not only in the patient search.
How: Initials/PersonCell (web) and Avatar (mobile) draw the picture over the initials, so a
doctor without one keeps the initials. Web: doctors table, review moderation, verification cards,
dashboard, record cards. Mobile: next-visit card, appointment list, records.

Verification
- TypeScript check and server build pass; the screens were not looked at yet.

## Demo doctor photos from Pexels (2026-12-30)

The ten invented demo doctors use stock photos (Pexels licence) cropped to the face, kept in
.local/demo-photos with their Pexels ids in SOURCES.txt. They are not in git. Replace them before
the app is published: real people should not appear under invented names and reviews.
`--seed-demo` now takes "First Last.jpg" or .png.

Verification
- The seed ran and the public photo address answered 200 image/jpeg for all ten.

## Photos in the administrator tables (2026-12-30)

Users, receptionists and the own account page now show photos (admin-only address
account/photo/user/{id}). Build passes; the screens were not looked at.

## SignalR removed from the project (2026-12-30)

What: the unused patient hub /hubs/patient and everything that served it are gone.
Why: the owner asked for it. AGENTS.md, ARCHITECTURE.md and REQUIREMENTS.md now say so.
How: LiveFeed implements ILiveUpdates itself; the broadcasts to all patients and the token in
the query string were removed. Blazor Server still uses SignalR inside the framework, and
removing that would mean rebuilding the web. Older entries above describe the earlier design.

## Twelve-hour times on the web (2026-12-30)

Labels.Time now shows h:mm with AM/PM in the screen language, the time pickers use AM/PM,
and notification and revision times are shown in clinic time (revisions showed UTC).
Build passes; overview (English) and schedule (Arabic) were checked on the test site.

## Whole-project clean-up against the engineering rules (2026-12-30)

What: server, web and mobile were reviewed for KISS, YAGNI, DRY, separation of concerns,
dependency injection, SOLID, OOP and reusable components, and the findings were fixed.

Why: the owner asked for it. The architecture and dependency direction were already sound; the
problems were repetition, magic strings, a few oversized screens and some dead code.

How
- Single definitions for: role names (Roles), upload limits (UploadLimits), page checks (Paging),
  active visit statuses, the sessions a staff member may see (StaffScope.Sessions), a user's full
  name, the signed-in doctor's profile and "this appointment is this doctor's".
- AppointmentAccess replaces the two flags of the booking authorization.
- Web: AdminOverview and StaffOverview split the home page; AppointmentTable, FieldValue and the
  shared Pager are reused.
- Mobile: useProfile, useUnreadNotices and useSpecialties share loads; useThemeStyles reads the
  colours itself; TabDot and two unused texts were removed.
- Fixed on the way: "View all days" on the appointments page always failed (it ordered after the
  projection); a patient's name could stack letter by letter in a narrow table; a declined demo
  payment showed the general failure text in the app.
- No business rule, database model or package changed.

Verification
- Server build 0 warnings; EF reports no model changes.
- The seven scripts in .local/run-regression.ps1 pass on the test database, after the last fix too. Their outdated parts
  (SignalR, the old doctor registration form) were brought up to date; the scripts are not in git.
- Looked at on the test site in English: doctor overview, all-days appointments, profile, account,
  patient history, reports, administrator overview, verification details, users.
- Mobile: type check and Android bundle pass. The app screens were not run on a device.

## Design and motion pass on the web and patient app (2026-12-31)

**What:** Restyled the management web (shell, cards, tables, statistics, empty and loading states,
sign-in and doctor registration) and every screen of the patient app, with shared motion on both.

**Why:** To make both apps more attractive and easier to read, without changing behaviour.

**How:** Web changes are in `wwwroot` (`app.css`, `components.css`, new `public.css` and
`motion.css`), the shared `EmptyState` and the pages that use it. App changes are shared components
(`FadeIn`, `PressScale`, `Segmented`, `IconBadge`, `EmptyState`, `ErrorState`) used by the screens.
No new packages; no business rule, API or authorization change. Animations follow the device
reduced-motion setting. Also fixed: the app home screen stayed empty right after sign-in.

**Verification:** `npm --prefix mobile run typecheck` passed. `dotnet build Clinova.sln` (separate
output folder, because a running server locked the default one) passed with no warnings. Pages were
viewed in a browser against a throwaway database in light and dark, English and Arabic. The app was
viewed only as Expo web: not on a phone or emulator, so native shadows, gradients and transitions are
unverified. The receptionist role and the queue-position card were not viewed.

## Doctor can close a session early (2026-12-31)

**What:** A doctor can close a session from its own day, without waiting for its end time. Bookings
that are not finished still block closing, and a closed session takes no more bookings. The web asks
for confirmation first.

**Why:** Requested by the user; replaces the Phase 06 rule "only after its end time".

**How:** `SessionService.CloseSessionAsync`, the appointments page, Arabic texts, and the rule in
`REQUIREMENTS.md` and `IMPLEMENTATION_PLAN.md`. No migration.

**Verification:** Build passed. On a throwaway database: an empty session of the day closed before its
end; a booked one and a future one were refused; booking the closed session returned 409.
`.local/verify-scheduling.ps1` was not run.

## Second clean-up pass over server, web and patient app (2026-12-31)

**What:** Removed what nothing used: an unused injected service, field and component parameter in
the web, template CSS rules, 14 Arabic texts left from the removed assistant and old screens, and in
the app `components/Row.tsx` and `assets/splash-icon.png`. In the app, the random id, the
direction arrows, the action outcome type and the registration checks are now each declared once,
outside the screens. `FOLDER_STRUCTURE.md`, `README.md` and `LIMITATIONS.md` match the code again.

**Why:** Requested by the user: cleaner code without unused files or functions.

**How:** No business rule, API, authorization, database or package change. `MedicalAccessConsent`
stays: it is part of the agreed model. The older requirement, architecture, plan and database
documents still describe the removed assistant and SignalR in places.

**Verification:** Server build passed with no warnings (separate output folder, because a running
server locked the default one). `npm --prefix mobile run typecheck` and an Android bundle export
passed; the registration checks were run on seven inputs. All seven scripts of
`.local/run-regression.ps1` passed, run from copies on a throwaway database and port 5199; the
authentication script still warns that it could not delete its synthetic accounts. The app screens
were not run on a device.
