namespace Clinova.Components.Shared;

// Where a person's picture is read from. Anyone may see an approved doctor; only an administrator
// may see a doctor who is still being reviewed, or another account.
public static class Photos
{
    public const string Own = "account/photo";

    public static string User(string userId) => $"account/photo/user/{userId}";

    public static string Doctor(int doctorId) => $"api/catalog/doctors/{doctorId}/photo";

    public static string DoctorForAdmin(int doctorId) => $"account/photo/doctor/{doctorId}";
}
