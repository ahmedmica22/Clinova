# Clinova — Software requirements specification V1.2
**Status:** renamed product and updated execution plan; functional baseline retained; conditions marked provisional/open are not approved business decisions.

## Scope and actors
- Patient: React Native mobile app only; search, book for self, queue, records, prescriptions, payments, reviews, notifications and clinic assistant.
- Doctor: Blazor management web; own schedule, visits, clinical records, prescriptions, feedback, and reception tasks if needed.
- Receptionist (optional): management web; assigned clinic's bookings, check-in, queue, payments and manual booking for an identified patient. No clinical access.
- Platform Admin: management web; users, clinic assignments, specialties, verification, moderation and operational reports. No default clinical access.
- One web application with role-specific navigation and shared components. One shared backend and SQL Server database.

## Functional requirements

| ID | Requirement | Required behavior |
|---|---|---|
| FR-01 | Authentication & authorization | Patient/doctor self-registration, sign-in/out, authenticated password change, profile updates, account activation/suspension, role and resource checks. Admin creates receptionist accounts. |
| FR-02 | Doctor verification | Submit professional information and protected documents, select existing clinic, pending review, admin approval/rejection with reason, resubmit, notify doctor. Only approved active doctors with active clinic and valid schedule accept bookings. |
| FR-03 | Patient management | Personal profile, own appointments and history, authorized medical history, prescriptions, payment history, notifications, AI assistant. |
| FR-04 | Doctor management | Photo, professional profile, specialty, qualifications, experience, biography, consultation/follow-up fees and eligibility window, schedule, own appointments and statistics. |
| FR-05 | Clinic management | Admin creates/updates/deactivates clinics, manages address/contact/hours, assigns or transfers doctors/receptionists. One current clinic per doctor; many doctors per clinic; receptionist optional. |
| FR-06 | Specialties | Admin manages and activates specialties; patients browse and filter. One primary specialty per doctor is the current proposed model. |
| FR-07 | Discovery | Search doctors by name, specialty, governorate, area, clinic, fees, ratings, availability. Sort by fee, rating, earliest appointment. Show only eligible providers. |
| FR-08 | Scheduling | Recurring weekly schedule, multiple non-overlapping dated sessions per day, breaks, holidays, exceptions, slot duration or queue capacity per session. Within clinic hours. Do not silently cancel existing bookings when schedules change. |
| FR-09 | Bookings | Support exclusive fixed-time slots and queue sessions, one mode per session. Auto-confirm, cancel, reschedule, manual booking by authorized staff, booking history, new/follow-up visits. Patient books only for self. |
| FR-10 | Visit lifecycle | Confirmed, CheckedIn, InConsultation, Completed, Cancelled, NoShow. Doctor/receptionist check-in; doctor starts/completes consultation. Manual no-show and queue management. |
| FR-11 | Reception | Admin assigns receptionists to clinics; clinic-only booking administration, payment recording, queue and check-in. Doctor can perform applicable reception tasks. |
| FR-12 | Medical records | Doctor records symptoms, diagnosis, notes, plan and follow-up; a doctor the patient has a booking with reads all of that patient's completed records. Patient views their whole completed records, including clinical notes, with no edits. Preserve revisions. Record required before completion. |
| FR-13 | Prescriptions | Authorized doctor creates optional prescription with multiple medication items (name, dosage, frequency, duration, instructions), preserves revisions; patient views/downloads/prints. |
| FR-14 | Payments | Consultation fee snapshot; pay at clinic or optional mock online card payment in mobile. Record amounts, transaction attempts/status/reference and history. Failed mock payment does not cancel booking. No real gateway, card details or money. |
| FR-15 | Reviews | One 1–5 rating/comment per completed appointment, attending patient only; public doctor average/reviews and admin moderation. |
| FR-16 | Notifications | Mobile push via FCM plus in-app history/read status/unread count. Confirmations, cancellations, reschedules, reminders, queue updates, prescription availability; web new-booking and verification notices. Durable scheduled reminders and retry. |
| FR-17 | Refresh | Management screens update themselves after a committed change; the patient app reads fresh data when a screen is shown, pulled or returns to the front. No SignalR (owner's decision, 2026-12-30). |
| FR-18 | AI clinic assistant | Arabic/English chat, new/history/delete conversation, public provider/clinic/specialty search in natural language, administrative app guidance and assisted booking only after explicit confirmation. Personal booking information remains inside authorized backend; no medical advice, sensitive inputs or direct AI database access. Gemini Free Tier is for synthetic/public development data only; production terms/privacy need review. |
| FR-19 | Dashboards | Doctor: own appointments, queue, schedule, records, prescriptions, statistics. Receptionist: clinic bookings, check-in, queue, payment. Admin: verification, clinic/user/specialty/receptionist management, moderation/reports. |
| FR-20 | Reports | Date-filtered appointment counts by state, patient/doctor/clinic counts and payment statistics restricted to permitted scope. Distinguish simulated and real at-clinic amounts. |

## Approved detailed business rules

1. Doctor can have one current clinic. Admin approval required after doctor registration; process future bookings before transferring doctor. Preserve historical clinic on WorkingSession.
2. Each working session is either FixedTimeSlot or Queue, never both. Multiple non-overlapping sessions per doctor per day are allowed. No past bookings, blocked slots, over-capacity bookings, or active duplicate fixed-slot reservations. Prevent overlapping patient fixed appointments.
3. Confirm a valid booking immediately; no doctor approval and no payment requirement. Patient can book only for self; staff can book for the actual patient they serve.
4. Fixed appointment patient cancellation/rescheduling must be at least two hours before scheduled time. Queue cancellation is allowed any time before consultation starts. A patient can reschedule a queue booking only before check-in. Rescheduling stays with the same doctor and keeps the agreed fee; choosing another doctor means cancelling and booking again. A doctor can close a session from its own day, before its end time too, with no unresolved bookings; a closed session takes no more bookings (approved 2026-12-31).
5. Queue order is booking order among checked-in patients; skip absent patients. No-show is set manually by authorized doctor/receptionist. Keep original queue number immutable; cancellation frees capacity without reusing numbers. Current position is derived, not permanently renumbered. Completed and no-show visits consume queue capacity; no-show reopening remains open. Check-in and consultation start are allowed only on the session date.
6. Doctor defines follow-up price and validity duration; validate an eligible completed consultation and link the follow-up. The visit date must fall within the window, the doctor's current settings apply, and each completed new consultation allows one active follow-up. Amount agreed at booking is immutable.
7. Completed visit requires MedicalRecord; prescription optional. Only authorized treating doctor writes clinical information. A doctor with a non-cancelled, non-no-show booking for the patient may read all of the patient's records; no separate consent step. Only the treating doctor writes, at any time, with revisions. Receptionist/admin have no default clinical access. Store revisions and audit metadata.
8. Payment usually recorded on arrival; unpaid visits may still begin/complete. Optional simulated online card payment uses a predetermined test flow (success/failure), server-derived amount and idempotency. Never accept real PAN/CVV. No real charge, settlement or refund. Label the simulation everywhere. Explicitly exclude simulated transactions from actual revenue, even if the demo displays a paid status.
9. Review one per completed visit. Status transitions and permissions are enforced by server-side services, not only UI.
10. Core booking must remain correct if live refresh, notification provider, or AI is unavailable.

## Non-functional requirements

| ID | Quality requirement | Acceptance expectation |
|---|---|---|
| NFR-01 | Security | HTTPS, hashed passwords, validated tokens/cookies, server-side resource authorization, input validation, least privilege, rate limiting, secure secrets, relevant XSS/CSRF protections. |
| NFR-02 | Privacy | Minimum necessary patient data, consent, restricted medical access, protected documents, no sensitive data in logs/lock-screen content/external AI calls. |
| NFR-03 | Performance | Provisional targets: search/book/dashboard/record retrieval ≤2s, realtime ≤1s, AI ≤10s under agreed test conditions. Define concurrency and percentile, then measure. |
| NFR-04 | Data integrity | Atomic reservation/capacity checks, unique active fixed slot, monotonic queue number, concurrency detection, retry-safe booking/payment, referential integrity. |
| NFR-05 | Scalability | Paginated queries, purposeful indexes, growing clinics/users/appointments; scale without redesigning business modules. |
| NFR-06 | Reliability | Controlled retries, explicit failures, no duplicate effects; external delivery failures must not invalidate committed operations. |
| NFR-07 | Availability | Recover after temporary interruptions, surface service unavailability, agree uptime target before production. |
| NFR-08 | Maintainability | SOLID, DI, SoC, simple clean layering, consistent naming, reusable components and documentation. |
| NFR-09 | Usability | Responsive accessible layouts, simple booking, clear errors and loading states, Arabic/English with RTL. |
| NFR-10 | Compatibility | Android/iOS React Native app; modern browsers with Blazor Server; consistent shared backend data. |
| NFR-11 | Backup & recovery | Secure regular backups and restore tests; define recovery time and point targets. |
| NFR-12 | Auditability | Who/what/when for approvals, booking transitions, payments and clinical changes; protected audit/revision data, no unnecessary sensitive logs. |
| NFR-13 | Realtime quality | Authorized subscriptions, reconnect and API refetch, correct data if messages are missed, database remains source of truth. |
| NFR-14 | AI safety and quality | Ground public facts in system data, independently authorize tools, confirm writes, keep sensitive prompts local, rate-limit and handle quota/failures. |
| NFR-15 | Testability | Unit/integration checks for critical rules, permissions, concurrent booking/capacity, payment idempotency, realtime reconnect, records, notifications and AI restrictions. |

## Out of scope
Real online card charging/payment gateway, sensitive medical AI advice/diagnosis/prescriptions, video consultation, SMS/WhatsApp, booking for others, multiple simultaneous clinics per doctor, WebAssembly client project, microservices, custom AI training, Docker until necessary. Refunds, partial payment policy, production retention/compliance and provider eligibility are not approved.

### MVP authentication scope

Registration and login do not require email confirmation. Email verification and email-based password recovery are deferred. Users can change their password while authenticated using their current password. Reset tokens must never be exposed in responses or logs.
