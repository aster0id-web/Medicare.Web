using MediCare.Data.Entities;

namespace MediCare.Services;

public interface IAppointmentService
{
    Task<IReadOnlyList<MedicalSpecialization>> GetSpecializationsAsync();
    Task<IReadOnlyList<DoctorDropdownItem>> GetDoctorsBySpecializationAsync(int specializationId);
    Task<AvailableSlotsData> GetAvailableSlotsAsync(int doctorId, DateTime date);
    Task<AppointmentRescheduleData?> GetAppointmentForRescheduleAsync(int appointmentId, string patientUserId);
    Task<AppointmentOperationResult> RescheduleAppointmentAsync(
        int appointmentId,
        string patientUserId,
        DateTime newDateTime);
    Task<AppointmentOperationResult> BookAppointmentAsync(
        string patientUserId,
        int doctorId,
        DateTime appointmentDateTime,
        string? notes,
        string? paymentMethod);
    Task<IReadOnlyList<Appointment>> GetAppointmentsForDoctorAsync(int doctorId);
    Task<AppointmentOperationResult> UpdateAppointmentStatusAsync(
        string doctorUserId,
        int appointmentId,
        AppointmentStatus status);
    Task<AppointmentOperationResult> CancelAppointmentAsync(string patientUserId, int appointmentId);
}