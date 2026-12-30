namespace Clinova.Application.Common;

// The role names stored with Identity, and the groups that authorization asks for.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Doctor = "Doctor";
    public const string Patient = "Patient";
    public const string Receptionist = "Receptionist";
    public const string Staff = Doctor + "," + Receptionist; // runs the day at a clinic
}
