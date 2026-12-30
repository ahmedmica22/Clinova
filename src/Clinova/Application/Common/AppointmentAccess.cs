namespace Clinova.Application.Common;

// Who may act on an appointment. A patient only ever means the one it belongs to.
internal enum AppointmentAccess
{
    PatientOrStaff, // the patient, the session's doctor or the clinic's receptionist
    Staff,          // the session's doctor or the clinic's receptionist
    Doctor          // the session's doctor only
}
