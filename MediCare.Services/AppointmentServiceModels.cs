using MediCare.Data.Entities;

namespace MediCare.Services;

public sealed record DoctorDropdownItem(int Id, string FullName, decimal ConsultationFee);

public sealed record AvailableSlotsData(IReadOnlyList<string> Slots, string? Message);

public sealed record AppointmentRescheduleData(
    int Id,
    int DoctorId,
    string DoctorName,
    string Specialization,
    DateTime AppointmentDateTime,
    string PaymentMethod,
    string PaymentStatus);

public enum AppointmentOperationCode
{
    Success,
    PastDate,
    Conflict,
    PatientNotFound,
    DoctorNotFound,
    AppointmentNotFound,
    InvalidStatus,
    InvalidAppointmentDateTime
}

public sealed record AppointmentOperationResult(
    AppointmentOperationCode Code,
    AppointmentStatus? Status = null,
    string? DoctorUserId = null,
    string? PatientUserId = null,
    string? ActorFullName = null,
    string? AppointmentDateTime = null);
