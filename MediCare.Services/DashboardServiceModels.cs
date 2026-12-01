using MediCare.Data.Entities;

namespace MediCare.Services;

public sealed record DoctorDashboardData(
    IReadOnlyList<Appointment> Appointments,
    int TotalAppointments,
    int ScheduledAppointments,
    int CompletedAppointments,
    decimal ConsultationFee,
    TimeSpan StartTime,
    TimeSpan EndTime,
    string AvailableDays);

public sealed record DoctorScheduleUpdateRequest(
    decimal ConsultationFee,
    TimeSpan StartTime,
    TimeSpan EndTime,
    IReadOnlyCollection<string> AvailableDays);

public enum DoctorScheduleUpdateCode
{
    Success,
    DoctorNotFound,
    InvalidSchedule
}

public sealed record DoctorCalendarEventData(
    int Id,
    string Title,
    DateTime Start,
    DateTime End,
    AppointmentStatus Status,
    string? Notes,
    string Color);

public sealed record PatientDashboardData(
    IReadOnlyList<Appointment> Appointments,
    IReadOnlyList<PatientMedicalRecordData> Records,
    string? MedicalHistory,
    string? Allergies);

public sealed record PatientMedicalRecordData(
    int Id,
    string FileName,
    string FilePath,
    string? Description,
    DateTime UploadedAt,
    string? DoctorName);

public sealed record PatientClinicalHistoryData(
    int PatientId,
    string PatientName,
    DateTime DateOfBirth,
    string? Allergies,
    string? MedicalHistory,
    IReadOnlyList<PatientClinicalAppointmentData> Appointments,
    IReadOnlyList<PatientMedicalRecordData> Records);

public sealed record PatientClinicalAppointmentData(
    int Id,
    string DoctorName,
    string Specialization,
    DateTime AppointmentDateTime,
    AppointmentStatus Status,
    string? DoctorNotes);

public sealed record AppointmentConfirmationData(
    int Id,
    string PatientName,
    string DoctorName,
    string Specialization,
    DateTime AppointmentDateTime,
    AppointmentStatus Status,
    string? Notes,
    string PaymentMethod,
    string PaymentStatus,
    decimal ConsultationFee);
