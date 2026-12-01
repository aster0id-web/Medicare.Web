using MediCare.Data;
using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public class AdminService : IAdminService
{
    private readonly MediCareDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminService(MediCareDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<AdminDashboardData> GetDashboardAsync()
    {
        var totalDoctors = await _dbContext.Doctors.CountAsync();
        var totalPatients = await _dbContext.Patients.CountAsync();
        var appointments = await _dbContext.Appointments
            .Include(appointment => appointment.Doctor)
                .ThenInclude(doctor => doctor!.Specialization)
            .Include(appointment => appointment.Patient)
            .ToListAsync();

        var appointmentsByDepartment = appointments
            .GroupBy(appointment => appointment.Doctor?.Specialization?.Name ?? "Unassigned")
            .Select(group => new AppointmentDepartmentCount(group.Key, group.Count()))
            .OrderBy(item => item.DepartmentName)
            .ToList();
        var completedRevenue = appointments
            .Where(appointment => appointment.Status == AppointmentStatus.Completed)
            .Sum(appointment => appointment.Doctor?.ConsultationFee ?? 0m);
        var expectedUpcomingRevenue = appointments
            .Where(appointment => appointment.Status == AppointmentStatus.Scheduled)
            .Sum(appointment => appointment.Doctor?.ConsultationFee ?? 0m);

        return new AdminDashboardData(
            appointments,
            totalDoctors,
            totalPatients,
            appointments.Count,
            appointmentsByDepartment,
            new AppointmentStatusCounts(
                appointments.Count(appointment => appointment.Status == AppointmentStatus.Scheduled),
                appointments.Count(appointment => appointment.Status == AppointmentStatus.Completed),
                appointments.Count(appointment => appointment.Status == AppointmentStatus.Cancelled)),
            completedRevenue,
            completedRevenue * 0.30m,
            expectedUpcomingRevenue);
    }

    public async Task<IReadOnlyList<Appointment>> GetAppointmentsForExportAsync()
    {
        return await _dbContext.Appointments
            .Include(appointment => appointment.Patient)
            .Include(appointment => appointment.Doctor)
                .ThenInclude(doctor => doctor!.Specialization)
            .OrderBy(appointment => appointment.AppointmentDateTime)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<MedicalSpecialization>> GetSpecializationsAsync()
    {
        return await _dbContext.MedicalSpecializations
            .OrderBy(specialization => specialization.Name)
            .ToListAsync();
    }

    public async Task AddSpecializationAsync(string? specializationName)
    {
        if (string.IsNullOrWhiteSpace(specializationName))
            return;

        var trimmedName = specializationName.Trim();
        var exists = await _dbContext.MedicalSpecializations
            .AnyAsync(s => s.Name.ToLower() == trimmedName.ToLower());
        if (exists)
            return;

        _dbContext.MedicalSpecializations.Add(new MedicalSpecialization
        {
            Name = trimmedName
        });
        await _dbContext.SaveChangesAsync();
    }

    public async Task<AdminUsersData> GetUsersAsync()
    {
        var users = await _dbContext.Users.ToDictionaryAsync(user => user.Id);
        var doctors = await _dbContext.Doctors
            .Include(doctor => doctor.Specialization)
            .ToListAsync();
        var patients = await _dbContext.Patients.ToListAsync();

        var doctorItems = doctors
            .Where(doctor => users.ContainsKey(doctor.UserId))
            .Select(doctor => new AdminUserListItemData(
                doctor.UserId,
                doctor.Id,
                $"{doctor.FirstName} {doctor.LastName}",
                users[doctor.UserId].Email ?? string.Empty,
                "Doctor",
                doctor.Specialization?.Name))
            .ToList();

        var patientItems = patients
            .Where(patient => users.ContainsKey(patient.UserId))
            .Select(patient => new AdminUserListItemData(
                patient.UserId,
                patient.Id,
                $"{patient.FirstName} {patient.LastName}",
                users[patient.UserId].Email ?? string.Empty,
                "Patient",
                null))
            .ToList();

        return new AdminUsersData(doctorItems, patientItems);
    }

    public async Task<AdminUserEditData?> GetUserForEditAsync(string userId)
    {
        var (user, role) = await FindManageableUserAsync(userId);
        if (user == null || role == null)
            return null;

        if (role == "Doctor")
        {
            var doctor = await _dbContext.Doctors.FirstOrDefaultAsync(profile => profile.UserId == user.Id);
            return doctor == null
                ? null
                : new AdminUserEditData(
                    user.Id,
                    user.Email ?? string.Empty,
                    role,
                    doctor.FirstName,
                    doctor.LastName,
                    user.NationalId,
                    doctor.SpecializationId,
                    null,
                    doctor.ConsultationFee,
                    doctor.StartTime,
                    doctor.EndTime,
                    doctor.AvailableDays);
        }

        var patient = await _dbContext.Patients.FirstOrDefaultAsync(profile => profile.UserId == user.Id);
        return patient == null
            ? null
            : new AdminUserEditData(
                user.Id,
                user.Email ?? string.Empty,
                role,
                patient.FirstName,
                patient.LastName,
                user.NationalId,
                null,
                patient.DateOfBirth);
    }

    public async Task<AdminServiceResult> UpdateUserAsync(AdminUserUpdateRequest request)
    {
        var (user, role) = await FindManageableUserAsync(request.UserId);
        if (user == null || role == null)
            return new AdminServiceResult(AdminServiceResultCode.UserNotFound);

        if (request.NationalId.Length != 14 || !request.NationalId.All(char.IsDigit))
            return new AdminServiceResult(AdminServiceResultCode.InvalidNationalId);

        if (await _dbContext.Users.AnyAsync(existingUser =>
                existingUser.NationalId == request.NationalId && existingUser.Id != user.Id))
        {
            return new AdminServiceResult(AdminServiceResultCode.NationalIdInUse);
        }

        Doctor? doctor = null;
        Patient? patient = null;
        if (role == "Doctor")
        {
            doctor = await _dbContext.Doctors.FirstOrDefaultAsync(profile => profile.UserId == user.Id);
            if (doctor == null)
                return new AdminServiceResult(AdminServiceResultCode.UserNotFound);

            if (!request.SpecializationId.HasValue ||
                !await _dbContext.MedicalSpecializations.AnyAsync(specialization =>
                    specialization.Id == request.SpecializationId.Value))
            {
                return new AdminServiceResult(AdminServiceResultCode.InvalidSpecialization);
            }

            if (request.ConsultationFee is < 100 or > 5000 ||
                request.StartTime < TimeSpan.Zero || request.EndTime > TimeSpan.FromDays(1) ||
                request.StartTime >= request.EndTime ||
                !IsValidDays(request.AvailableDays))
                return new AdminServiceResult(AdminServiceResultCode.InvalidDoctorSchedule);
        }
        else
        {
            patient = await _dbContext.Patients.FirstOrDefaultAsync(profile => profile.UserId == user.Id);
            if (patient == null)
                return new AdminServiceResult(AdminServiceResultCode.UserNotFound);

            if (!request.DateOfBirth.HasValue)
                return new AdminServiceResult(AdminServiceResultCode.DateOfBirthRequired);
        }

        user.NationalId = request.NationalId;
        if (doctor != null)
        {
            doctor.FirstName = request.FirstName;
            doctor.LastName = request.LastName;
            doctor.SpecializationId = request.SpecializationId!.Value;
            doctor.ConsultationFee = request.ConsultationFee;
            doctor.StartTime = request.StartTime;
            doctor.EndTime = request.EndTime;
            doctor.AvailableDays = string.Join(',', request.AvailableDays!);
        }
        else if (patient != null)
        {
            patient.FirstName = request.FirstName;
            patient.LastName = request.LastName;
            patient.DateOfBirth = request.DateOfBirth!.Value;
        }

        await _dbContext.SaveChangesAsync();
        return new AdminServiceResult(AdminServiceResultCode.Success);
    }

    private static bool IsValidDays(IReadOnlyCollection<string>? days) =>
        days is { Count: > 0 } && days.All(day => Enum.GetNames<DayOfWeek>().Contains(day, StringComparer.Ordinal));

    public async Task<AdminUserDeleteData?> GetUserForDeleteAsync(string userId)
    {
        var (user, role) = await FindManageableUserAsync(userId);
        if (user == null || role == null)
            return null;

        var fullName = role == "Doctor"
            ? await _dbContext.Doctors
                .Where(profile => profile.UserId == user.Id)
                .Select(profile => profile.FirstName + " " + profile.LastName)
                .FirstOrDefaultAsync()
            : await _dbContext.Patients
                .Where(profile => profile.UserId == user.Id)
                .Select(profile => profile.FirstName + " " + profile.LastName)
                .FirstOrDefaultAsync();

        return fullName == null
            ? null
            : new AdminUserDeleteData(user.Id, fullName, user.Email ?? string.Empty, role);
    }

    public async Task<AdminServiceResult> DeleteUserAsync(string userId)
    {
        var (user, role) = await FindManageableUserAsync(userId);
        if (user == null || role == null)
            return new AdminServiceResult(AdminServiceResultCode.UserNotFound);

        var doctor = role == "Doctor"
            ? await _dbContext.Doctors.FirstOrDefaultAsync(profile => profile.UserId == user.Id)
            : null;
        var patient = role == "Patient"
            ? await _dbContext.Patients.FirstOrDefaultAsync(profile => profile.UserId == user.Id)
            : null;

        if (doctor == null && patient == null)
            return new AdminServiceResult(AdminServiceResultCode.UserNotFound);

        var hasLinkedRecords = doctor != null
            ? await _dbContext.Appointments.AnyAsync(appointment => appointment.DoctorId == doctor.Id) ||
              await _dbContext.MedicalRecords.AnyAsync(record => record.DoctorId == doctor.Id)
            : await _dbContext.Appointments.AnyAsync(appointment => appointment.PatientId == patient!.Id) ||
              await _dbContext.MedicalRecords.AnyAsync(record => record.PatientId == patient!.Id);

        if (hasLinkedRecords)
            return new AdminServiceResult(AdminServiceResultCode.LinkedRecords);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        if (doctor != null)
            _dbContext.Doctors.Remove(doctor);
        else
            _dbContext.Patients.Remove(patient!);

        try
        {
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                return new AdminServiceResult(AdminServiceResultCode.DeleteFailed);
            }

            await transaction.CommitAsync();
            return new AdminServiceResult(AdminServiceResultCode.Success);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return new AdminServiceResult(AdminServiceResultCode.LinkedRecords);
        }
    }

    public async Task<AdminAppointmentEditData?> GetAppointmentForEditAsync(int appointmentId)
    {
        var appointment = await _dbContext.Appointments
            .Include(item => item.Doctor)
            .Include(item => item.Patient)
            .FirstOrDefaultAsync(item => item.Id == appointmentId);
        if (appointment == null)
            return null;

        var doctors = await _dbContext.Doctors
            .OrderBy(doctor => doctor.LastName)
            .ThenBy(doctor => doctor.FirstName)
            .ToListAsync();

        return new AdminAppointmentEditData(appointment, doctors);
    }

    public async Task<AdminAppointmentResult> UpdateAppointmentAsync(AdminAppointmentUpdateRequest request)
    {
        var appointment = await _dbContext.Appointments
            .FirstOrDefaultAsync(item => item.Id == request.AppointmentId);
        if (appointment == null)
            return new AdminAppointmentResult(AdminAppointmentResultCode.AppointmentNotFound);

        if (!await _dbContext.Doctors.AnyAsync(doctor => doctor.Id == request.DoctorId))
            return new AdminAppointmentResult(AdminAppointmentResultCode.DoctorNotFound);

        if (!Enum.IsDefined(request.Status))
            return new AdminAppointmentResult(AdminAppointmentResultCode.InvalidStatus);

        if (request.Status != AppointmentStatus.Cancelled &&
            await _dbContext.Appointments.AnyAsync(other =>
                other.Id != appointment.Id &&
                other.Status != AppointmentStatus.Cancelled &&
                other.AppointmentDateTime == request.AppointmentDateTime &&
                (other.DoctorId == request.DoctorId || other.PatientId == appointment.PatientId)))
        {
            return new AdminAppointmentResult(AdminAppointmentResultCode.Conflict);
        }

        appointment.DoctorId = request.DoctorId;
        appointment.AppointmentDateTime = request.AppointmentDateTime;
        appointment.Status = request.Status;
        appointment.Notes = request.Notes;

        try
        {
            await _dbContext.SaveChangesAsync();
            return new AdminAppointmentResult(AdminAppointmentResultCode.Success);
        }
        catch (DbUpdateException)
        {
            return new AdminAppointmentResult(AdminAppointmentResultCode.Conflict);
        }
    }

    public async Task<AdminAppointmentResult> UpdateAppointmentStatusAsync(
        int appointmentId,
        AppointmentStatus status)
    {
        var appointment = await _dbContext.Appointments
            .FirstOrDefaultAsync(item => item.Id == appointmentId);
        if (appointment == null)
            return new AdminAppointmentResult(AdminAppointmentResultCode.AppointmentNotFound);

        if (appointment.Status != AppointmentStatus.Scheduled ||
            status is not (AppointmentStatus.Completed or AppointmentStatus.Cancelled))
        {
            return new AdminAppointmentResult(AdminAppointmentResultCode.InvalidStatus);
        }

        appointment.Status = status;
        await _dbContext.SaveChangesAsync();
        return new AdminAppointmentResult(AdminAppointmentResultCode.Success);
    }

    public async Task<AdminAppointmentResult> DeleteAppointmentAsync(int appointmentId)
    {
        var appointment = await _dbContext.Appointments
            .FirstOrDefaultAsync(item => item.Id == appointmentId);
        if (appointment == null)
            return new AdminAppointmentResult(AdminAppointmentResultCode.AppointmentNotFound);

        _dbContext.Appointments.Remove(appointment);
        await _dbContext.SaveChangesAsync();
        return new AdminAppointmentResult(AdminAppointmentResultCode.Success);
    }

    private async Task<(ApplicationUser? User, string? Role)> FindManageableUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return (null, null);

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.Contains("Doctor") ? "Doctor" : roles.Contains("Patient") ? "Patient" : null;
        return (user, role);
    }
}
