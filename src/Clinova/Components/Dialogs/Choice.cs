namespace Clinova.Components.Dialogs;

public sealed record Choice(int Id);

public sealed record ChosenDate(DateOnly Date);

public sealed record SlotChoice(int SessionId, int? SlotId, int? PatientId);

public sealed record SpecialtyEntry(string Name, string? Description, bool IsActive);

public sealed record ScheduleEntry(Application.DTOs.ScheduleInput Schedule, DateOnly Date);

public sealed record StaffEntry(string FirstName, string LastName, string Email, string Password, int ClinicId);

public sealed record PrescriptionEntry(string? GeneralInstructions, List<Application.DTOs.ItemInput> Items);

public sealed record ExceptionEntry(Application.DTOs.ExceptionInput Input);

public sealed record HoursEntry(List<Application.DTOs.WorkingHoursInput> Days);
