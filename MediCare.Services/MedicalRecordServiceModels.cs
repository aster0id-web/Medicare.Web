namespace MediCare.Services;

public enum MedicalRecordUploadStatus
{
    Success,
    PatientNotFound,
    PatientProfileNotFound,
    DoctorNotFound
}

public sealed record MedicalRecordUploadTargetResult(
    MedicalRecordUploadStatus Status,
    int? PatientId = null,
    int? DoctorId = null);

public sealed record MedicalRecordPatientLookup(
    int Id,
    string FullName,
    string NationalId,
    DateTime DateOfBirth,
    string? Allergies);

public sealed record MedicalRecordSummary(
    int Id,
    string FileName,
    string FilePath,
    string? Description,
    DateTime UploadedAt,
    string? DoctorName);

public sealed record AuthorizedMedicalRecordResult(
    bool IsAuthorized,
    string? FileName = null,
    string? FilePath = null);
