using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinova.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229213226_IncludeCompletedInActiveSlotIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Appointments_AppointmentSlotId",
            table: "Appointments");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_AppointmentSlotId",
            table: "Appointments",
            column: "AppointmentSlotId",
            unique: true,
            filter: "[AppointmentSlotId] IS NOT NULL AND [Status] IN (1, 2, 3, 4)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Appointments_AppointmentSlotId",
            table: "Appointments");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_AppointmentSlotId",
            table: "Appointments",
            column: "AppointmentSlotId",
            unique: true,
            filter: "[AppointmentSlotId] IS NOT NULL AND [Status] IN (1, 2, 3)");
    }
}
