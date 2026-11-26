namespace MediCare.Services;

public interface IMedicalRecordService
{
    Task<IReadOnlyList<MedicalRecordPatientLookup>> GetPatientsForUploadAsync();
    Task<MedicalRecordUploadTargetResult> GetUploadTargetAsync(string nationalId, string doctorUserId);
    Task SaveRecordAsync(
        int patientId,
        int doctorId,
        string fileName,
        string relativePath,
        string? description);
    Task<IReadOnlyList<MedicalRecordSummary>> GetPatientRecordsAsync(string nationalId);
    Task<AuthorizedMedicalRecordResult?> GetAuthorizedRecordAsync(
        int recordId,
        string currentUserId,
        bool isDoctorOrAdmin);
}
