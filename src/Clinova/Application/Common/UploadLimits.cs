namespace Clinova.Application.Common;

// The largest files the application accepts.
public static class UploadLimits
{
    public const int Megabyte = 1024 * 1024;
    public const int Document = 5 * Megabyte;
    public const int Photo = 2 * Megabyte;
    public const int FormOverhead = 65536; // room in a request for the form around its file
}
