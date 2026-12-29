using Clinova.Application.DTOs;
using Clinova.Domain.Entities;

namespace Clinova.Application.Common;

internal static class PrescriptionItems
{
    public static ItemInput ToInput(PrescriptionItem i) =>
        new(i.MedicationName, i.Dosage, i.Frequency, i.Duration, i.Instructions);
}
