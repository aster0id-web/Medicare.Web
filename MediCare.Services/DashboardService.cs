using MediCare.Data;
using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public class DashboardService : IDashboardService
{
    private readonly MediCareDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;

    public DashboardService(MediCareDbContext dbContext, IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<DoctorDashboardData?> GetDoctorDashboardAsync(string doctorUserId)
    {
        var doctor = await _dbContext.Doctors
            .FirstOrDefaultAsync(profile => profile.UserId == doctorUserId);
        if (doctor == null)
            return null;

        var appointments = await _dbContext.Appointments
            .Include(appointment => appointment.Patient)
            .Where(appointment => appointment.DoctorId == doctor.Id)
            .OrderBy(appointment => appointment.AppointmentDateTime)
            .ToListAsync();

        return new DoctorDashboardData(
            appointments,
            appointments.Count,
            appointments.Count(appointment => appointment.Status == AppointmentStatus.Scheduled),
            appointments.Count(appointment => appointment.Status == AppointmentStatus.Completed),
            doctor.ConsultationFee,
            doctor.StartTime,
            doctor.EndTime,
            doctor.AvailableDays);
    }

    public async Task<DoctorScheduleUpdateCode> UpdateDoctorScheduleAsync(
        string doctorUserId,
        DoctorScheduleUpdateRequest request)
    {
        var doctor = await _dbContext.Doctors.FirstOrDefaultAsync(profile => profile.UserId == doctorUserId);
        if (doctor == null)
            return DoctorScheduleUpdateCode.DoctorNotFound;

        if (request.ConsultationFee is < 100 or > 5000 ||
            request.StartTime < TimeSpan.Zero || request.EndTime > TimeSpan.FromDays(1) ||
            request.StartTime >= request.EndTime || request.AvailableDays.Count == 0 ||
            request.AvailableDays.Any(day => !Enum.GetNames<DayOfWeek>().Contains(day, StringComparer.Ordinal)))
            return DoctorScheduleUpdateCode.InvalidSchedule;

        doctor.ConsultationFee = request.ConsultationFee;
        doctor.StartTime = request.StartTime;
        doctor.EndTime = request.EndTime;
        doctor.AvailableDays = string.Join(',', request.AvailableDays);
        await _dbContext.SaveChangesAsync();
        return DoctorScheduleUpdateCode.Success;
    }

    public async Task<IReadOnlyList<DoctorCalendarEventData>?> GetDoctorCalendarEventsAsync(string doctorUserId)
    {
        var doctor = await _dbContext.Doctors
            .FirstOrDefaultAsync(profile => profile.UserId == doctorUserId);
        if (doctor == null)
            return null;

        var appointments = await _dbContext.Appointments
            .Include(appointment => appointment.Patient)
            .Where(appointment => appointment.DoctorId == doctor.Id)
            .OrderBy(appointment => appointment.AppointmentDateTime)
            .ToListAsync();

        return appointments
            .Select(appointment => new DoctorCalendarEventData(
                appointment.Id,
                $"{appointment.Patient?.FirstName} {appointment.Patient?.LastName}".Trim(),
                appointment.AppointmentDateTime,
                appointment.AppointmentDateTime.AddMinutes(30),
                appointment.Status,
                appointment.Notes,
                appointment.Status switch
                {
                    AppointmentStatus.Scheduled => "#0d6efd",
                    AppointmentStatus.Completed => "#198754",
                    AppointmentStatus.Cancelled => "#dc3545",
                    _ => "#6c757d"
                }))
            .ToList();
    }

    public async Task<PatientDashboardData?> GetPatientDashboardAsync(string patientUserId)
    {
        var patient = await _dbContext.Patients
            .FirstOrDefaultAsync(profile => profile.UserId == patientUserId);
        if (patient == null)
            return null;

        var appointments = await _dbContext.Appointments
            .Include(appointment => appointment.Doctor)
                .ThenInclude(doctor => doctor!.Specialization)
            .Where(appointment => appointment.PatientId == patient.Id)
            .OrderByDescending(appointment => appointment.AppointmentDateTime)
            .ToListAsync();

        var records = await _dbContext.MedicalRecords
            .Where(record => record.PatientId == patient.Id)
            .OrderByDescending(record => record.UploadedAt)
            .Select(record => new PatientMedicalRecordData(
                record.Id,
                record.FileName,
                record.FilePath,
                record.Description,
                record.UploadedAt,
                _dbContext.Doctors
                    .Where(doctor => doctor.Id == record.DoctorId)
                    .Select(doctor => doctor.FirstName + " " + doctor.LastName)
                    .FirstOrDefault()))
            .ToListAsync();

        return new PatientDashboardData(appointments, records, patient.MedicalHistory, patient.Allergies);
    }

    public async Task<bool> UpdatePatientMedicalProfileAsync(string patientUserId, string? medicalHistory, string? allergies)
    {
        var patients = await _unitOfWork.Patients.GetAllAsync();
        var patient = patients.FirstOrDefault(profile => profile.UserId == patientUserId);
        if (patient == null)
            return false;

        patient.MedicalHistory = string.IsNullOrWhiteSpace(medicalHistory) ? null : medicalHistory.Trim();
        patient.Allergies = string.IsNullOrWhiteSpace(allergies) ? null : allergies.Trim();
        _unitOfWork.Patients.Update(patient);
        await _unitOfWork.SaveAsync();
        return true;
    }

    public async Task<PatientClinicalHistoryData?> GetPatientClinicalHistoryAsync(int patientId)
    {
        var patient = await _dbContext.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(profile => profile.Id == patientId);
        if (patient == null)
            return null;

        var appointments = await _dbContext.Appointments
            .AsNoTracking()
            .Include(appointment => appointment.Doctor)
                .ThenInclude(doctor => doctor!.Specialization)
            .Where(appointment => appointment.PatientId == patientId)
            .OrderByDescending(appointment => appointment.AppointmentDateTime)
            .Select(appointment => new PatientClinicalAppointmentData(
                appointment.Id,
                appointment.Doctor == null
                    ? "Doctor unavailable"
                    : appointment.Doctor.FirstName + " " + appointment.Doctor.LastName,
                appointment.Doctor != null && appointment.Doctor.Specialization != null
                    ? appointment.Doctor.Specialization.Name
                    : "General care",
                appointment.AppointmentDateTime,
                appointment.Status,
                appointment.Notes))
            .ToListAsync();

        var records = await _dbContext.MedicalRecords
            .AsNoTracking()
            .Where(record => record.PatientId == patientId)
            .OrderByDescending(record => record.UploadedAt)
            .Select(record => new PatientMedicalRecordData(
                record.Id,
                record.FileName,
                record.FilePath,
                record.Description,
                record.UploadedAt,
                _dbContext.Doctors
                    .Where(doctor => doctor.Id == record.DoctorId)
                    .Select(doctor => doctor.FirstName + " " + doctor.LastName)
                    .FirstOrDefault()))
            .ToListAsync();

        return new PatientClinicalHistoryData(
            patient.Id,
            $"{patient.FirstName} {patient.LastName}".Trim(),
            patient.DateOfBirth,
            patient.Allergies,
            patient.MedicalHistory,
            appointments,
            records);
    }

    public async Task<AppointmentConfirmationData?> GetAppointmentConfirmationAsync(
        int appointmentId,
        string currentUserId,
        bool isDoctorOrAdmin)
    {
        var appointment = await _dbContext.Appointments
            .AsNoTracking()
            .Include(item => item.Patient)
            .Include(item => item.Doctor)
                .ThenInclude(doctor => doctor!.Specialization)
            .FirstOrDefaultAsync(item => item.Id == appointmentId);
        if (appointment?.Patient == null || appointment.Doctor == null)
            return null;

        if (!isDoctorOrAdmin && appointment.Patient.UserId != currentUserId)
            return null;

        return new AppointmentConfirmationData(
            appointment.Id,
            $"{appointment.Patient.FirstName} {appointment.Patient.LastName}".Trim(),
            $"{appointment.Doctor.FirstName} {appointment.Doctor.LastName}".Trim(),
            appointment.Doctor.Specialization?.Name ?? "General care",
            appointment.AppointmentDateTime,
            appointment.Status,
            appointment.Notes,
            appointment.PaymentMethod,
            appointment.PaymentStatus,
            appointment.Doctor.ConsultationFee);
    }
}
