# Known limitations

Clinova is a development build. Nothing is deployed and it is not ready for real patients.

## Simulated or unverified
- Card payments are a mock. No money moves. The mock charge runs inside the scheduling
  transaction; a real gateway needs a pending payment confirmed outside it.
- Push notifications are recorded and marked sent by a fake sender. There is no FCM project.
- The Gemini adapter was checked against a stub only: no key, model id or quota verified.
- The patient app type-checks and bundles for Android but has not run on a device or
  emulator. iOS is untested.

## Not done
- Email confirmation and password recovery.
- Partial payments and refunds.
- A screen to read the audit log.
- Malware scanning of uploads.
- Load or performance testing: the two-second targets in the requirements are not measured.
- A test project. The verification scripts used during development are kept outside the
  repository.

## Before real use
- Serve only over HTTPS with a real certificate, and set AllowedHosts.
- Keep Jwt:Key and provider keys in a secret store, and persist the data protection keys.
- Run one server instance. Live updates and reminders are in-process; several instances
  need a shared message channel for them and a single reminder worker.
- Decide data retention, privacy notice and provider terms for clinical data.
- Add monitoring, alerting and scheduled backups with restore drills.
- Review dependency advisories: npm reports moderate ones in the Expo tooling.
- The assistant's keyword checks cannot recognise every medical or identifying sentence.
