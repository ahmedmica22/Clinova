using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class DoctorVerificationDocument
{
    private DoctorVerificationDocument() { }

    public DoctorVerificationDocument(
        int doctorId,
        VerificationDocumentType documentType,
        string fileUrl,
        DateTimeOffset uploadedAt)
    {
        DoctorId = doctorId;
        DocumentType = documentType;
        FileUrl = fileUrl;
        UploadedAt = uploadedAt;
    }

    public int Id { get; private set; }
    public int DoctorId { get; private set; }
    public VerificationDocumentType DocumentType { get; private set; }
    public string FileUrl { get; private set; } = null!;
    public DateTimeOffset UploadedAt { get; private set; }
}
