namespace MediCare.Services;

public interface IDashboardService
{
    Task<DoctorDashboardData?> GetDoctorDashboardAsync(string doctorUserId);
    Task<DoctorScheduleUpdateCode> UpdateDoctorScheduleAsync(string doctorUserId, DoctorScheduleUpdateRequest request);
    Task<IReadOnlyList<DoctorCalendarEventData>?> GetDoctorCalendarEventsAsync(string doctorUserId);
    Task<PatientDashboardData?> GetPatientDashboardAsync(string patientUserId);
    Task<bool> UpdatePatientMedicalProfileAsync(string patientUserId, string? medicalHistory, string? allergies);
    Task<PatientClinicalHistoryData?> GetPatientClinicalHistoryAsync(int patientId);
    Task<AppointmentConfirmationData?> GetAppointmentConfirmationAsync(
        int appointmentId,
        string currentUserId,
        bool isDoctorOrAdmin);
}
