using MediCare.Data.Entities;

namespace MediCare.Services;

public sealed record AdminDashboardData(
    IReadOnlyList<Appointment> Appointments,
    int TotalDoctors,
    int TotalPatients,
    int TotalAppointments,
    IReadOnlyList<AppointmentDepartmentCount> AppointmentsByDepartment,
    AppointmentStatusCounts AppointmentStatusCounts,
    decimal CompletedRevenue,
    decimal ClinicShare,
    decimal ExpectedUpcomingRevenue);

public sealed record AppointmentDepartmentCount(string DepartmentName, int AppointmentCount);

public sealed record AppointmentStatusCounts(int Scheduled, int Completed, int Cancelled);

public sealed record AdminUserListItemData(
    string UserId,
    int ProfileId,
    string FullName,
    string Email,
    string Role,
    string? Specialization);

public sealed record AdminUsersData(
    IReadOnlyList<AdminUserListItemData> Doctors,
    IReadOnlyList<AdminUserListItemData> Patients);

public sealed record AdminUserEditData(
    string UserId,
    string Email,
    string Role,
    string FirstName,
    string LastName,
    string NationalId,
    int? SpecializationId,
    DateTime? DateOfBirth,
    decimal ConsultationFee = 400,
    TimeSpan StartTime = default,
    TimeSpan EndTime = default,
    string AvailableDays = "Sunday,Monday,Tuesday,Wednesday,Thursday");

public sealed record AdminUserUpdateRequest(
    string UserId,
    string FirstName,
    string LastName,
    string NationalId,
    int? SpecializationId,
    DateTime? DateOfBirth,
    decimal ConsultationFee = 400,
    TimeSpan StartTime = default,
    TimeSpan EndTime = default,
    IReadOnlyCollection<string>? AvailableDays = null);

public sealed record AdminUserDeleteData(
    string UserId,
    string FullName,
    string Email,
    string Role);

public enum AdminServiceResultCode
{
    Success,
    UserNotFound,
    InvalidNationalId,
    NationalIdInUse,
    InvalidSpecialization,
    InvalidDoctorSchedule,
    DateOfBirthRequired,
    LinkedRecords,
    DeleteFailed
}

public sealed record AdminServiceResult(AdminServiceResultCode Code);

public sealed record AdminAppointmentEditData(
    Appointment Appointment,
    IReadOnlyList<Doctor> Doctors);

public sealed record AdminAppointmentUpdateRequest(
    int AppointmentId,
    int DoctorId,
    DateTime AppointmentDateTime,
    AppointmentStatus Status,
    string? Notes);

public enum AdminAppointmentResultCode
{
    Success,
    AppointmentNotFound,
    DoctorNotFound,
    Conflict,
    InvalidStatus
}

public sealed record AdminAppointmentResult(AdminAppointmentResultCode Code);
