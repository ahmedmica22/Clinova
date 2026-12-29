using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class ClinicWorkingHour
{
    private ClinicWorkingHour() { }

    public ClinicWorkingHour(
        int clinicId,
        DayOfWeek dayOfWeek,
        TimeOnly openingTime,
        TimeOnly closingTime)
    {
        ClinicId = clinicId;
        DayOfWeek = dayOfWeek;
        OpeningTime = openingTime;
        ClosingTime = closingTime;
    }

    public int Id { get; private set; }
    public int ClinicId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly OpeningTime { get; private set; }
    public TimeOnly ClosingTime { get; private set; }
}
