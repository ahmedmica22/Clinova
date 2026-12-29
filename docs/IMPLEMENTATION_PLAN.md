# Clinova — full implementation plan (13 phases)

Follow the phases in sequence. This is a **plan, not implemented code**. Build and verify at the end of every phase; stop for the user's review before advancing. Maintain docs/PROGRESS.md with actual completed tasks, commands, test results, blockers and design decisions. Do not mark a phase complete just because files were generated. All later features are specified now, but do not scaffold unused implementations in Phase 1.

## Phase 01 — Project Setup & Foundation
**Goal:** runnable single-production-assembly Blazor Server foundation.
- Inspect repository, installed .NET SDK and dependencies first. Choose a supported installed SDK and compatible packages; preserve existing work.
- Create Clinova solution and src/Clinova/Clinova.csproj (Blazor Web App, InteractiveServer; no separate .Client project).
- Install/configure MudBlazor and interactive layout/providers; controller registration/routing and small non-sensitive health/sample endpoint.
- Establish clean layers, naming, nullable reference types, .editorconfig, .gitignore, configuration, built-in DI, minimal shared layout. Avoid placeholders and unnecessary dependencies.
- Use Program.cs as composition root; keep root namespace Clinova and assembly Clinova.dll.
**Acceptance:** dotnet build; start server if runnable; verify a MudBlazor interaction and REST endpoint. Confirm one production csproj. Report setup and SDK/version choices; stop. **Do not implement entities yet.**

## Phase 02 — Domain Entities, Enums & EF Core Configurations
**Goal:** implement the 27-entity logical model and important rules.
- Read DATABASE.md and DBML. Implement domain entities, appropriate constructors/state changes, enums and necessary focused abstractions.
- Put ApplicationUser : IdentityUser (and Identity framework models) in Infrastructure.Identity; one-to-one business profiles with unique UserId; avoid domain dependencies on Identity/EF Core.
- Define per-entity Fluent API configurations with nullability, FK/alternate/composite keys, conditional checks, indexes, money precision, timestamps, revision history and delete behavior. Preserve historical fees and clinic snapshots.
- Design/implement business invariants in domain/application; database constraints must complement transactional multi-row checks. Do not create a redundant generic repository.
**Acceptance:** build; review mapping versus 27 entities, 40 logical relationships plus Identity infrastructure; verify cardinalities and constraints, distinguish logical relationship minima enforced by service. No migration applied.

## Phase 03 — DbContext, Migrations & Seeding
- Configure ApplicationDbContext with ASP.NET Core Identity and SQL Server; explicit registrations and IDbContextFactory for short operation contexts.
- Use ClinovaDb for the development database; connection supplied via user secrets/configuration, never committed. Add migrations tooling with compatible versions.
- Generate initial migration and inspect SQL: filtered active-slot/queue uniqueness, unique profile/review/medical-record keys, revision indexes, composite session/slot FK, check constraints, restricted deletes.
- Seed roles, sample specialties, clinics and synthetic records only. No fixed production passwords.
**Acceptance:** build; generate and inspect migration; apply only to authorized disposable dev DB if available; verify SQL Server tables and constraint behavior. If SQL Server unavailable, report explicitly and don't claim migration tested.

## Phase 04 — Authentication & Authorization
- Configure Identity account workflows, patient and doctor registration, login/logout, authenticated password change, activation and role management.
- Cookie authentication for web management; JWT bearer authentication for mobile API/hub. Keep token signing secrets server-side.
- Enforce identity and role/resource authorization in application services as well as endpoints. Role-scoped access, doctor own data, receptionist own clinic, patient own data, admin no default clinical access.
- Ensure pending doctors cannot book or appear publicly; roles/admin bootstrap with safe approved dev setup; no credential disclosure.
**Acceptance:** test correct role routing and permission matrix; 401/403 and resource ownership checks; deactivated/pending accounts restricted. Verify mobile endpoint rejects management-only actions and cross-user access.

## Phase 05 — Clinics, Doctors & Search
- Admin manage clinics, working hours, specialties, receptionist accounts, assignments and doctor verification.
- Doctor registration professional details and protected documents, approval/rejection/reason/resubmission; approve assignment and schedule readiness.
- Doctor public profile, fees/follow-up settings, filters and sorting via paginated LINQ projections and appropriate indexes.
- Transfer only after future bookings are resolved; deactivations prevent new bookings. Preserve history.
**Acceptance:** demonstrate approval workflow, role restriction, one current clinic per doctor, query/search filters and hidden pending/inactive data. Document protected file storage and transfer handling.

## Phase 06 — Scheduling & Appointment Booking
- Implement weekly schedules, exceptions, dated sessions, slot generation and queue capacity. Clinic hours, no overlapping sessions; each session has exactly one booking mode.
- Fixed booking: valid exclusive slot; queue booking: atomic capacity check and monotonic queue number; idempotent auto-confirm; enforce patient ownership and no overlapping fixed visits.
- Cancel/reschedule; fixed patient cutoff two hours; queue cancellable before consultation starts; stable queue number, release cancelled capacity, manually mark no-show; skip absent patients.
- Role-scoped manual bookings and check-in; visit lifecycle, follow-up eligibility, historical consultation fee, transactional changes and state transition constraints.
- Completion depends on existence of medical record (implemented fully in phase 07); until then do not expose a bypass.
**Acceptance:** relational concurrency tests for simultaneous last slot/queue place, uniqueness/retry behavior, cancellations, queue position/number, invalid states and authorization. Confirm open queue/follow-up rules before affected features.

## Phase 07 — Medical Records & Prescriptions
- Create one MedicalRecord per appointment, require it before completion; only treating authorized doctors may create/modify. Patient-facing information, own history, other-doctor consent authorization.
- Optional prescriptions, normalized PrescriptionItems and minimum one item for final prescription; protect medical downloads/printing.
- Immutable revision snapshots and audit metadata; no raw clinical payloads in application logs; avoid cascade removal of history.
**Acceptance:** no completion without medical record; no cross-patient or receptionist/admin clinical leakage; prior-doctor access only when authorized; consent revoke and revision behavior. Test unauthorized document access.

## Phase 08 — Payments & Reviews
- At-clinic payment recording by authorized staff; consultation amount from booking snapshot; unpaid visit may still proceed.
- Mock online card payment adapter; test-only data and server-chosen amount/result; pending/succeeded/failed attempts, reference, idempotency, simulated flag. Label mock payment clearly in UI/reporting; not real settlement.
- Failed payment leaves booking intact; no real card/credentials, real gateway or refunds in scope. Do not add partial payment business flows unless approved.
- Ratings 1–5 and one review per completed appointment, owner-only submission; admin moderation and average rating.
**Acceptance:** mock success/failure/retries test; duplicate payment denied/idempotent; real clinic revenue excludes simulated attempts; rating/contact permissions and uniqueness.

## Phase 09 — SignalR & Notifications
- Authorized app events after database commit for appointment, availability, check-in, queue and payment updates; target authorized users/groups only, connection recovery and fresh data retrieval.
- Blazor Server dashboard refresh via application notification mechanism; distinguish internal Blazor circuit from app hub. Do not expose other patient data.
- In-app notification history/read status and count; FCM adapter for mobile pushes; durable reminders with BackgroundService, retries and fake adapter for local development.
- Minimal non-sensitive notifications; personal/clinical data never in lock-screen payload.
**Acceptance:** test reconnect/refetch, correct scope, notification retry and failure isolation, committed booking remains correct if event or push fails. Actual FCM delivery requires valid approved test credentials/device.

## Phase 10 — MudBlazor Management Dashboards
- Implement role-specific web pages in the single Clinova project: doctor schedule/appointments/queue/clinical/prescriptions; receptionist bookings/check-in/queue/payment; admin management/verification/moderation/reports.
- Reuse genuine common components: appointment grid/status chip/filters/dialogs/loading/empty/error states/statistics card/notification badge.
- Role-aware navigation, accessible responsive design, Arabic/English RTL; avoid duplicated services and domain logic in Razor.
- Show real-time updates; management users only; payment status clearly distinguishes simulation.
**Acceptance:** demonstrate all role workflows and inappropriate access blocked server-side; no repeated business rules; verify loading/error/empty states, RTL/navigation; validate actual dashboard data.

## Phase 11 — React Native Patient Application
- Separate mobile workspace under mobile/; patient-only auth/API; secure platform-appropriate token handling, API URL configuration.
- Browse specialties/doctors/availability, fixed/queue booking, self-cancel/reschedule, visits, payment demo, medical records/prescriptions, reviews and notifications.
- Handle SignalR reconnection and authoritative refresh, FCM token registration, permission and token refresh. Use Arabic/English and RTL; accessible screens.
- Provide screen/navigation structure for clinic assistant; AI integration occurs next phase.
**Acceptance:** verify patient-only flows on available Android/iOS environment(s), unauthenticated restrictions, refresh/reconnect and error handling; report toolchain/device/platform limitations.

## Phase 12 — Gemini AI Clinic Assistant
- Implement controlled admin/public catalog chatbot with Arabic/English, conversation history/start/delete. Use server-side HttpClient, secure key, compatible model/provider configuration.
- Natural-language public doctor/clinic/specialty lookup via allowed typed tools. Personal appointment information handled locally in authorized backend without submission to Gemini.
- No medical advice, diagnosis, prescriptions, sensitive patient data, arbitrary tool/SQL access or unconfirmed booking writes. Use input policy checks, validated output and explicit confirmation for writes. Synthetic/public-only Free Tier testing.
- Add rate limits, quota/error handling and fake provider when test credentials unavailable.
**Acceptance:** verify public lookup facts come from system data; no unauthorized writes or sensitive prompts and no clinical guidance; test tool authorization, confirmation, deletion, failures. Do not imply production provider suitability.

## Phase 13 — Testing, Polish & Deployment Preparation
- Review requirement traceability and security; regression tests for roles, concurrency, data integrity, medical records, payments, queue, real-time, notifications, AI and mobile/web.
- Test actual SQL Server relational behavior, back up and restore development data; validate API performance targets with agreed load/conditions.
- Finalize run instructions, sample configuration, approved synthetic demo data, migration/recovery procedure and limitations; deploy only to explicitly authorized destination.
- Review HTTPS, secret management, production privacy/retention/provider terms, monitoring, failure handling and mobile builds. Docker optional later, not a mandatory dependency.
**Acceptance:** documented commands and actual pass/fail results, known limitations, verified build/runtime and reproducible setup. No claim of production readiness without evidence and user approval.

## Open decisions (confirm before affected phase)

Approved by the user for Phase 06:
- Rescheduling stays with the same doctor and keeps the agreed fee.
- A patient can reschedule a queue booking only before check-in.
- Check-in and consultation start are allowed only on the session date (Egypt local date).
- A follow-up visit date must be within the doctor's follow-up window, counted from completion; the current doctor settings apply; one active follow-up per completed new consultation.
- A queue no-show consumes capacity; checked-in patients keep queue-number priority.
- A session can be closed only after its end time, with no unresolved bookings.

Approved by the user for Phase 07 (2026-12-30):
- A doctor with a booking for the patient reads all of the patient's records; this replaces the separate consent step.
- The patient sees the whole record, including clinical notes, once the visit is completed.
- The treating doctor may edit records and prescriptions at any time; previous versions are kept.

Still open:
- Installed SDK and actual development SQL Server instance; never hard-code credentials.
- Reopening a no-show appointment.
- Handling future appointments and payments during clinic closure/transfer/schedule changes.
- Partial payments/refunds not approved; schema supports multiple attempts, not a mandate to implement partial payment.
- Record retention/deletion, sensitive field visibility, legal/provider suitability before production.
- Booking horizon and timezone; initial local intervals in Egypt, no overnight sessions (provisional).
- Exact string lengths and unspecified enum members; performance percentile, concurrency load, uptime/backup targets.
- Test strategy: propose optional test project only if approved; it is not an additional production assembly.

## Definition of done for every phase
- Inspect current code and constraints first; preserve user changes.
- Relevant business rules and architecture maintained; no speculative dependencies, scope changes or extra production .NET projects.
- Build and targeted tests actually executed where possible, report command and result; manual verification clearly marked.
- Update PROGRESS.md with status, completed items, changed paths, acceptance results, blockers and next phase.
- Explain What / Why / How, patterns/principles and tradeoffs; stop at review checkpoint. No automatic progression without user approval.

Phase 04 MVP scope excludes email verification and email-based password recovery.
