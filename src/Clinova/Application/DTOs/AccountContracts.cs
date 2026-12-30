namespace Clinova.Application.DTOs;

public sealed record AccountResult(bool Succeeded, string[] Errors);
public sealed record PatientSession(string AccessToken, string RefreshToken);
public sealed record AccountProfile(string FirstName, string LastName, string? Email, bool HasPhoto);
