using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Clinova.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228142754_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AspNetRoles",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                FirstName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                LastName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ProfileImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                AccessFailedCount = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Clinics",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Governorate = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Area = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Address = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clinics", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Specialties",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Specialties", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetRoleClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserLogins",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                table.ForeignKey(
                    name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserRoles",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserTokens",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                table.ForeignKey(
                    name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                Action = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                EntityName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                EntityId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditLogs_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "DeviceTokens",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Token = table.Column<string>(type: "nvarchar(max)", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Platform = table.Column<int>(type: "int", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DeviceTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_DeviceTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Patients",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                Gender = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Patients", x => x.Id);
                table.ForeignKey(
                    name: "FK_Patients_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "ClinicWorkingHours",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ClinicId = table.Column<int>(type: "int", nullable: false),
                DayOfWeek = table.Column<int>(type: "int", nullable: false),
                OpeningTime = table.Column<TimeOnly>(type: "time", nullable: false),
                ClosingTime = table.Column<TimeOnly>(type: "time", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ClinicWorkingHours", x => x.Id);
                table.CheckConstraint("CK_ClinicWorkingHour_1", "[ClosingTime] > [OpeningTime]");
                table.ForeignKey(
                    name: "FK_ClinicWorkingHours_Clinics_ClinicId",
                    column: x => x.ClinicId,
                    principalTable: "Clinics",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Receptionists",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ClinicId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Receptionists", x => x.Id);
                table.ForeignKey(
                    name: "FK_Receptionists_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Receptionists_Clinics_ClinicId",
                    column: x => x.ClinicId,
                    principalTable: "Clinics",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Doctors",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ClinicId = table.Column<int>(type: "int", nullable: true),
                SpecialtyId = table.Column<int>(type: "int", nullable: false),
                Biography = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Qualifications = table.Column<string>(type: "nvarchar(max)", nullable: false),
                YearsOfExperience = table.Column<int>(type: "int", nullable: false),
                ConsultationFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                FollowUpFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                FollowUpValidDays = table.Column<int>(type: "int", nullable: false),
                VerificationStatus = table.Column<int>(type: "int", nullable: false),
                RejectionReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                VerifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                VerifiedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Doctors", x => x.Id);
                table.CheckConstraint("CK_Doctor_1", "[YearsOfExperience] >= 0 AND [ConsultationFee] >= 0 AND [FollowUpFee] >= 0 AND [FollowUpValidDays] >= 0");
                table.ForeignKey(
                    name: "FK_Doctors_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Doctors_AspNetUsers_VerifiedByUserId",
                    column: x => x.VerifiedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Doctors_Clinics_ClinicId",
                    column: x => x.ClinicId,
                    principalTable: "Clinics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Doctors_Specialties_SpecialtyId",
                    column: x => x.SpecialtyId,
                    principalTable: "Specialties",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Conversations",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PatientId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Conversations", x => x.Id);
                table.ForeignKey(
                    name: "FK_Conversations_Patients_PatientId",
                    column: x => x.PatientId,
                    principalTable: "Patients",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "DoctorSchedules",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DoctorId = table.Column<int>(type: "int", nullable: false),
                DayOfWeek = table.Column<int>(type: "int", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                BookingType = table.Column<int>(type: "int", nullable: false),
                SlotDurationMinutes = table.Column<int>(type: "int", nullable: true),
                MaxCapacity = table.Column<int>(type: "int", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DoctorSchedules", x => x.Id);
                table.CheckConstraint("CK_DoctorSchedule_1", "[EndTime] > [StartTime]");
                table.CheckConstraint("CK_DoctorSchedule_2", "([BookingType] = 1 AND [SlotDurationMinutes] IS NOT NULL AND [SlotDurationMinutes] > 0 AND [MaxCapacity] IS NULL) OR ([BookingType] = 2 AND [MaxCapacity] IS NOT NULL AND [MaxCapacity] > 0 AND [SlotDurationMinutes] IS NULL)");
                table.ForeignKey(
                    name: "FK_DoctorSchedules_Doctors_DoctorId",
                    column: x => x.DoctorId,
                    principalTable: "Doctors",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "DoctorVerificationDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DoctorId = table.Column<int>(type: "int", nullable: false),
                DocumentType = table.Column<int>(type: "int", nullable: false),
                FileUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DoctorVerificationDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_DoctorVerificationDocuments_Doctors_DoctorId",
                    column: x => x.DoctorId,
                    principalTable: "Doctors",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "MedicalAccessConsents",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PatientId = table.Column<int>(type: "int", nullable: false),
                DoctorId = table.Column<int>(type: "int", nullable: false),
                GrantedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MedicalAccessConsents", x => x.Id);
                table.ForeignKey(
                    name: "FK_MedicalAccessConsents_Doctors_DoctorId",
                    column: x => x.DoctorId,
                    principalTable: "Doctors",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_MedicalAccessConsents_Patients_PatientId",
                    column: x => x.PatientId,
                    principalTable: "Patients",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "ScheduleExceptions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DoctorId = table.Column<int>(type: "int", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time", nullable: true),
                EndTime = table.Column<TimeOnly>(type: "time", nullable: true),
                ExceptionType = table.Column<int>(type: "int", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScheduleExceptions", x => x.Id);
                table.CheckConstraint("CK_ScheduleException_1", "([StartTime] IS NULL AND [EndTime] IS NULL) OR ([StartTime] IS NOT NULL AND [EndTime] IS NOT NULL AND [EndTime] > [StartTime])");
                table.ForeignKey(
                    name: "FK_ScheduleExceptions_Doctors_DoctorId",
                    column: x => x.DoctorId,
                    principalTable: "Doctors",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "ChatMessages",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ConversationId = table.Column<int>(type: "int", nullable: false),
                SenderType = table.Column<int>(type: "int", nullable: false),
                Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChatMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_ChatMessages_Conversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "Conversations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WorkingSessions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DoctorId = table.Column<int>(type: "int", nullable: false),
                ClinicId = table.Column<int>(type: "int", nullable: false),
                DoctorScheduleId = table.Column<int>(type: "int", nullable: true),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                BookingType = table.Column<int>(type: "int", nullable: false),
                SlotDurationMinutes = table.Column<int>(type: "int", nullable: true),
                MaxCapacity = table.Column<int>(type: "int", nullable: true),
                LastQueueNumber = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkingSessions", x => x.Id);
                table.CheckConstraint("CK_WorkingSession_1", "[EndTime] > [StartTime] AND [LastQueueNumber] >= 0");
                table.CheckConstraint("CK_WorkingSession_2", "([BookingType] = 1 AND [SlotDurationMinutes] IS NOT NULL AND [SlotDurationMinutes] > 0 AND [MaxCapacity] IS NULL) OR ([BookingType] = 2 AND [MaxCapacity] IS NOT NULL AND [MaxCapacity] > 0 AND [SlotDurationMinutes] IS NULL)");
                table.ForeignKey(
                    name: "FK_WorkingSessions_Clinics_ClinicId",
                    column: x => x.ClinicId,
                    principalTable: "Clinics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_WorkingSessions_DoctorSchedules_DoctorScheduleId",
                    column: x => x.DoctorScheduleId,
                    principalTable: "DoctorSchedules",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_WorkingSessions_Doctors_DoctorId",
                    column: x => x.DoctorId,
                    principalTable: "Doctors",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "AppointmentSlots",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                WorkingSessionId = table.Column<int>(type: "int", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                IsBlocked = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AppointmentSlots", x => x.Id);
                table.UniqueConstraint("AK_AppointmentSlots_WorkingSessionId_Id", x => new { x.WorkingSessionId, x.Id });
                table.CheckConstraint("CK_AppointmentSlot_1", "[EndTime] > [StartTime]");
                table.ForeignKey(
                    name: "FK_AppointmentSlots_WorkingSessions_WorkingSessionId",
                    column: x => x.WorkingSessionId,
                    principalTable: "WorkingSessions",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Appointments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PatientId = table.Column<int>(type: "int", nullable: false),
                WorkingSessionId = table.Column<int>(type: "int", nullable: false),
                AppointmentSlotId = table.Column<int>(type: "int", nullable: true),
                QueueNumber = table.Column<int>(type: "int", nullable: true),
                AppointmentType = table.Column<int>(type: "int", nullable: false),
                PreviousAppointmentId = table.Column<int>(type: "int", nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                ConsultationFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                BookedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CheckedInAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CancellationReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                IdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Appointments", x => x.Id);
                table.CheckConstraint("CK_Appointment_1", "[ConsultationFee] >= 0");
                table.CheckConstraint("CK_Appointment_2", "([AppointmentSlotId] IS NOT NULL AND [QueueNumber] IS NULL) OR ([AppointmentSlotId] IS NULL AND [QueueNumber] IS NOT NULL AND [QueueNumber] > 0)");
                table.ForeignKey(
                    name: "FK_Appointments_AppointmentSlots_WorkingSessionId_AppointmentSlotId",
                    columns: x => new { x.WorkingSessionId, x.AppointmentSlotId },
                    principalTable: "AppointmentSlots",
                    principalColumns: new[] { "WorkingSessionId", "Id" });
                table.ForeignKey(
                    name: "FK_Appointments_Appointments_PreviousAppointmentId",
                    column: x => x.PreviousAppointmentId,
                    principalTable: "Appointments",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Appointments_AspNetUsers_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Appointments_Patients_PatientId",
                    column: x => x.PatientId,
                    principalTable: "Patients",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Appointments_WorkingSessions_WorkingSessionId",
                    column: x => x.WorkingSessionId,
                    principalTable: "WorkingSessions",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "MedicalRecords",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AppointmentId = table.Column<int>(type: "int", nullable: false),
                Symptoms = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Diagnosis = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ClinicalNotes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TreatmentPlan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                FollowUpRecommendations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PatientSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MedicalRecords", x => x.Id);
                table.ForeignKey(
                    name: "FK_MedicalRecords_Appointments_AppointmentId",
                    column: x => x.AppointmentId,
                    principalTable: "Appointments",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                AppointmentId = table.Column<int>(type: "int", nullable: true),
                Title = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                NotificationType = table.Column<int>(type: "int", nullable: false),
                IsRead = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ReadAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ScheduledAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                DeliveryStatus = table.Column<int>(type: "int", nullable: false),
                AttemptCount = table.Column<int>(type: "int", nullable: false),
                NextAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.CheckConstraint("CK_Notification_1", "[AttemptCount] >= 0");
                table.ForeignKey(
                    name: "FK_Notifications_Appointments_AppointmentId",
                    column: x => x.AppointmentId,
                    principalTable: "Appointments",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Notifications_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Payments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AppointmentId = table.Column<int>(type: "int", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                PaymentMethod = table.Column<int>(type: "int", nullable: false),
                TransactionStatus = table.Column<int>(type: "int", nullable: false),
                TransactionReference = table.Column<string>(type: "nvarchar(450)", nullable: true),
                IdempotencyKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                IsSimulated = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                PaidAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payments", x => x.Id);
                table.CheckConstraint("CK_Payment_1", "[Amount] > 0");
                table.ForeignKey(
                    name: "FK_Payments_Appointments_AppointmentId",
                    column: x => x.AppointmentId,
                    principalTable: "Appointments",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Payments_AspNetUsers_RecordedByUserId",
                    column: x => x.RecordedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Reviews",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AppointmentId = table.Column<int>(type: "int", nullable: false),
                Rating = table.Column<int>(type: "int", nullable: false),
                Comment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsVisible = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reviews", x => x.Id);
                table.CheckConstraint("CK_Review_1", "[Rating] BETWEEN 1 AND 5");
                table.ForeignKey(
                    name: "FK_Reviews_Appointments_AppointmentId",
                    column: x => x.AppointmentId,
                    principalTable: "Appointments",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "MedicalRecordRevisions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MedicalRecordId = table.Column<int>(type: "int", nullable: false),
                VersionNumber = table.Column<int>(type: "int", nullable: false),
                Symptoms = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Diagnosis = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ClinicalNotes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TreatmentPlan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                FollowUpRecommendations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PatientSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MedicalRecordRevisions", x => x.Id);
                table.ForeignKey(
                    name: "FK_MedicalRecordRevisions_AspNetUsers_ChangedByUserId",
                    column: x => x.ChangedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_MedicalRecordRevisions_MedicalRecords_MedicalRecordId",
                    column: x => x.MedicalRecordId,
                    principalTable: "MedicalRecords",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Prescriptions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MedicalRecordId = table.Column<int>(type: "int", nullable: false),
                GeneralInstructions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Prescriptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Prescriptions_MedicalRecords_MedicalRecordId",
                    column: x => x.MedicalRecordId,
                    principalTable: "MedicalRecords",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "PrescriptionItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PrescriptionId = table.Column<int>(type: "int", nullable: false),
                MedicationName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Dosage = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Frequency = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Duration = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Instructions = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PrescriptionItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_PrescriptionItems_Prescriptions_PrescriptionId",
                    column: x => x.PrescriptionId,
                    principalTable: "Prescriptions",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "PrescriptionRevisions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PrescriptionId = table.Column<int>(type: "int", nullable: false),
                VersionNumber = table.Column<int>(type: "int", nullable: false),
                GeneralInstructions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PreviousItemsSnapshot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PrescriptionRevisions", x => x.Id);
                table.ForeignKey(
                    name: "FK_PrescriptionRevisions_AspNetUsers_ChangedByUserId",
                    column: x => x.ChangedByUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_PrescriptionRevisions_Prescriptions_PrescriptionId",
                    column: x => x.PrescriptionId,
                    principalTable: "Prescriptions",
                    principalColumn: "Id");
            });

        migrationBuilder.InsertData(
            table: "AspNetRoles",
            columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
            values: new object[,]
            {
                { "clinova-role-admin", "clinova-role-v1-admin", "Admin", "ADMIN" },
                { "clinova-role-doctor", "clinova-role-v1-doctor", "Doctor", "DOCTOR" },
                { "clinova-role-patient", "clinova-role-v1-patient", "Patient", "PATIENT" },
                { "clinova-role-receptionist", "clinova-role-v1-receptionist", "Receptionist", "RECEPTIONIST" }
            });

        migrationBuilder.InsertData(
            table: "Clinics",
            columns: new[] { "Id", "Address", "Area", "CreatedAt", "Description", "Governorate", "IsActive", "Name", "PhoneNumber" },
            values: new object[] { 1, "Demo address", "Demo Area", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Synthetic development clinic", "Cairo", true, "Clinova Demo Clinic", "Demo contact" });

        migrationBuilder.InsertData(
            table: "Specialties",
            columns: new[] { "Id", "Description", "IsActive", "Name" },
            values: new object[,]
            {
                { 1, "Synthetic sample specialty", true, "General Practice" },
                { 2, "Synthetic sample specialty", true, "Dermatology" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_AppointmentSlotId",
            table: "Appointments",
            column: "AppointmentSlotId",
            unique: true,
            filter: "[AppointmentSlotId] IS NOT NULL AND [Status] IN (1, 2, 3)");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_CreatedByUserId_IdempotencyKey",
            table: "Appointments",
            columns: new[] { "CreatedByUserId", "IdempotencyKey" },
            unique: true,
            filter: "[IdempotencyKey] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_PatientId_Status",
            table: "Appointments",
            columns: new[] { "PatientId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_PreviousAppointmentId",
            table: "Appointments",
            column: "PreviousAppointmentId");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_WorkingSessionId_AppointmentSlotId",
            table: "Appointments",
            columns: new[] { "WorkingSessionId", "AppointmentSlotId" });

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_WorkingSessionId_QueueNumber",
            table: "Appointments",
            columns: new[] { "WorkingSessionId", "QueueNumber" },
            unique: true,
            filter: "[QueueNumber] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_WorkingSessionId_Status",
            table: "Appointments",
            columns: new[] { "WorkingSessionId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_AppointmentSlots_WorkingSessionId_StartTime",
            table: "AppointmentSlots",
            columns: new[] { "WorkingSessionId", "StartTime" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AspNetRoleClaims_RoleId",
            table: "AspNetRoleClaims",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "RoleNameIndex",
            table: "AspNetRoles",
            column: "NormalizedName",
            unique: true,
            filter: "[NormalizedName] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserClaims_UserId",
            table: "AspNetUserClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserLogins_UserId",
            table: "AspNetUserLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserRoles_RoleId",
            table: "AspNetUserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "EmailIndex",
            table: "AspNetUsers",
            column: "NormalizedEmail");

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            table: "AspNetUsers",
            column: "NormalizedUserName",
            unique: true,
            filter: "[NormalizedUserName] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_EntityName_EntityId",
            table: "AuditLogs",
            columns: new[] { "EntityName", "EntityId" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_UserId",
            table: "AuditLogs",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ChatMessages_ConversationId_CreatedAt",
            table: "ChatMessages",
            columns: new[] { "ConversationId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Clinics_Governorate_Area",
            table: "Clinics",
            columns: new[] { "Governorate", "Area" });

        migrationBuilder.CreateIndex(
            name: "IX_ClinicWorkingHours_ClinicId",
            table: "ClinicWorkingHours",
            column: "ClinicId");

        migrationBuilder.CreateIndex(
            name: "IX_Conversations_PatientId",
            table: "Conversations",
            column: "PatientId");

        migrationBuilder.CreateIndex(
            name: "IX_DeviceTokens_TokenHash",
            table: "DeviceTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DeviceTokens_UserId",
            table: "DeviceTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Doctors_ClinicId_SpecialtyId",
            table: "Doctors",
            columns: new[] { "ClinicId", "SpecialtyId" });

        migrationBuilder.CreateIndex(
            name: "IX_Doctors_SpecialtyId",
            table: "Doctors",
            column: "SpecialtyId");

        migrationBuilder.CreateIndex(
            name: "IX_Doctors_UserId",
            table: "Doctors",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Doctors_VerifiedByUserId",
            table: "Doctors",
            column: "VerifiedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_DoctorSchedules_DoctorId",
            table: "DoctorSchedules",
            column: "DoctorId");

        migrationBuilder.CreateIndex(
            name: "IX_DoctorVerificationDocuments_DoctorId",
            table: "DoctorVerificationDocuments",
            column: "DoctorId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicalAccessConsents_DoctorId",
            table: "MedicalAccessConsents",
            column: "DoctorId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicalAccessConsents_PatientId",
            table: "MedicalAccessConsents",
            column: "PatientId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicalRecordRevisions_ChangedByUserId",
            table: "MedicalRecordRevisions",
            column: "ChangedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_MedicalRecordRevisions_MedicalRecordId_VersionNumber",
            table: "MedicalRecordRevisions",
            columns: new[] { "MedicalRecordId", "VersionNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MedicalRecords_AppointmentId",
            table: "MedicalRecords",
            column: "AppointmentId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_AppointmentId",
            table: "Notifications",
            column: "AppointmentId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_DeliveryStatus_NextAttemptAt",
            table: "Notifications",
            columns: new[] { "DeliveryStatus", "NextAttemptAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_UserId_IsRead",
            table: "Notifications",
            columns: new[] { "UserId", "IsRead" });

        migrationBuilder.CreateIndex(
            name: "IX_Patients_UserId",
            table: "Patients",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Payments_AppointmentId_IdempotencyKey",
            table: "Payments",
            columns: new[] { "AppointmentId", "IdempotencyKey" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Payments_RecordedByUserId",
            table: "Payments",
            column: "RecordedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Payments_TransactionReference",
            table: "Payments",
            column: "TransactionReference",
            unique: true,
            filter: "[TransactionReference] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_PrescriptionItems_PrescriptionId",
            table: "PrescriptionItems",
            column: "PrescriptionId");

        migrationBuilder.CreateIndex(
            name: "IX_PrescriptionRevisions_ChangedByUserId",
            table: "PrescriptionRevisions",
            column: "ChangedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_PrescriptionRevisions_PrescriptionId_VersionNumber",
            table: "PrescriptionRevisions",
            columns: new[] { "PrescriptionId", "VersionNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Prescriptions_MedicalRecordId",
            table: "Prescriptions",
            column: "MedicalRecordId");

        migrationBuilder.CreateIndex(
            name: "IX_Receptionists_ClinicId",
            table: "Receptionists",
            column: "ClinicId");

        migrationBuilder.CreateIndex(
            name: "IX_Receptionists_UserId",
            table: "Receptionists",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_AppointmentId",
            table: "Reviews",
            column: "AppointmentId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ScheduleExceptions_DoctorId",
            table: "ScheduleExceptions",
            column: "DoctorId");

        migrationBuilder.CreateIndex(
            name: "IX_Specialties_Name",
            table: "Specialties",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_WorkingSessions_ClinicId",
            table: "WorkingSessions",
            column: "ClinicId");

        migrationBuilder.CreateIndex(
            name: "IX_WorkingSessions_DoctorId_Date",
            table: "WorkingSessions",
            columns: new[] { "DoctorId", "Date" });

        migrationBuilder.CreateIndex(
            name: "IX_WorkingSessions_DoctorScheduleId",
            table: "WorkingSessions",
            column: "DoctorScheduleId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AspNetRoleClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserLogins");

        migrationBuilder.DropTable(
            name: "AspNetUserRoles");

        migrationBuilder.DropTable(
            name: "AspNetUserTokens");

        migrationBuilder.DropTable(
            name: "AuditLogs");

        migrationBuilder.DropTable(
            name: "ChatMessages");

        migrationBuilder.DropTable(
            name: "ClinicWorkingHours");

        migrationBuilder.DropTable(
            name: "DeviceTokens");

        migrationBuilder.DropTable(
            name: "DoctorVerificationDocuments");

        migrationBuilder.DropTable(
            name: "MedicalAccessConsents");

        migrationBuilder.DropTable(
            name: "MedicalRecordRevisions");

        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "Payments");

        migrationBuilder.DropTable(
            name: "PrescriptionItems");

        migrationBuilder.DropTable(
            name: "PrescriptionRevisions");

        migrationBuilder.DropTable(
            name: "Receptionists");

        migrationBuilder.DropTable(
            name: "Reviews");

        migrationBuilder.DropTable(
            name: "ScheduleExceptions");

        migrationBuilder.DropTable(
            name: "AspNetRoles");

        migrationBuilder.DropTable(
            name: "Conversations");

        migrationBuilder.DropTable(
            name: "Prescriptions");

        migrationBuilder.DropTable(
            name: "MedicalRecords");

        migrationBuilder.DropTable(
            name: "Appointments");

        migrationBuilder.DropTable(
            name: "AppointmentSlots");

        migrationBuilder.DropTable(
            name: "Patients");

        migrationBuilder.DropTable(
            name: "WorkingSessions");

        migrationBuilder.DropTable(
            name: "DoctorSchedules");

        migrationBuilder.DropTable(
            name: "Doctors");

        migrationBuilder.DropTable(
            name: "AspNetUsers");

        migrationBuilder.DropTable(
            name: "Clinics");

        migrationBuilder.DropTable(
            name: "Specialties");
    }
}
