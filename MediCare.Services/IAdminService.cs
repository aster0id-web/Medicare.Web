using MediCare.Data.Entities;

namespace MediCare.Services;

public interface IAdminService
{
    Task<AdminDashboardData> GetDashboardAsync();
    Task<IReadOnlyList<Appointment>> GetAppointmentsForExportAsync();
    Task<IReadOnlyList<MedicalSpecialization>> GetSpecializationsAsync();
    Task AddSpecializationAsync(string? specializationName);
    Task<AdminUsersData> GetUsersAsync();
    Task<AdminUserEditData?> GetUserForEditAsync(string userId);
    Task<AdminServiceResult> UpdateUserAsync(AdminUserUpdateRequest request);
    Task<AdminUserDeleteData?> GetUserForDeleteAsync(string userId);
    Task<AdminServiceResult> DeleteUserAsync(string userId);
    Task<AdminAppointmentEditData?> GetAppointmentForEditAsync(int appointmentId);
    Task<AdminAppointmentResult> UpdateAppointmentAsync(AdminAppointmentUpdateRequest request);
    Task<AdminAppointmentResult> UpdateAppointmentStatusAsync(int appointmentId, AppointmentStatus status);
    Task<AdminAppointmentResult> DeleteAppointmentAsync(int appointmentId);
}
