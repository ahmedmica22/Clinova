namespace Clinova.Application.DTOs;

public sealed record AccountResult(bool Succeeded, string[] Errors);
public sealed record PatientSession(string AccessToken, string RefreshToken);
