using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IUnitOfWork _unitOfWork;

    public AppointmentService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<MedicalSpecialization>> GetSpecializationsAsync()
    {
        var specializations = await _unitOfWork.MedicalSpecializations.GetAllAsync();
        return specializations.OrderBy(s => s.Name).ToList();
    }

    public async Task<IReadOnlyList<DoctorDropdownItem>> GetDoctorsBySpecializationAsync(int specializationId)
    {
        var doctors = await _unitOfWork.Doctors.GetAllAsync();
        return doctors
            .Where(doctor => doctor.SpecializationId == specializationId)
            .Select(doctor => new DoctorDropdownItem(
                doctor.Id,
                $"{doctor.FirstName} {doctor.LastName}",
                doctor.ConsultationFee))
            .ToList();
    }

    public async Task<AvailableSlotsData> GetAvailableSlotsAsync(int doctorId, DateTime date)
    {
        var today = DateTime.Today;
        if (date.Date < today)
            return new AvailableSlotsData(Array.Empty<string>(), "Choose a future date.");

        var doctors = await _unitOfWork.Doctors.GetAllAsync();
        var doctor = doctors.FirstOrDefault(candidate => candidate.Id == doctorId);
        if (doctor == null)
            return new AvailableSlotsData(Array.Empty<string>(), "Doctor not found.");

        var availableDays = doctor.AvailableDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var dayName = date.DayOfWeek.ToString();
        if (!availableDays.Contains(dayName, StringComparer.Ordinal))
            return new AvailableSlotsData(Array.Empty<string>(), $"Dr. {doctor.FirstName} {doctor.LastName} is not available on {dayName}s. Available days: {string.Join(", ", availableDays)}.");

        var appointments = await _unitOfWork.Appointments.GetAllAsync();
        var bookedTimes = appointments
            .Where(appointment => appointment.DoctorId == doctorId &&
                                  appointment.AppointmentDateTime.Date == date.Date &&
                                  appointment.Status != AppointmentStatus.Cancelled)
            .Select(appointment => appointment.AppointmentDateTime)
            .ToHashSet();

        var now = DateTime.Now;
        var availableSlots = new List<string>();
        var slotDuration = TimeSpan.FromMinutes(30);
        var start = date.Date.Add(doctor.StartTime);
        var end = date.Date.Add(doctor.EndTime);

        for (var slot = start; slot.Add(slotDuration) <= end; slot = slot.Add(slotDuration))
        {
            if (date.Date == today && slot < now)
                continue;

            if (!bookedTimes.Contains(slot))
                availableSlots.Add(slot.ToString("HH:mm"));
        }

        return new AvailableSlotsData(availableSlots, availableSlots.Count == 0 ? "No available slots for this day." : null);
    }

    public async Task<AppointmentRescheduleData?> GetAppointmentForRescheduleAsync(
        int appointmentId,
        string patientUserId)
    {
        var patients = await _unitOfWork.Patients.GetAllAsync();
        var patient = patients.FirstOrDefault(candidate => candidate.UserId == patientUserId);
        if (patient == null)
            return null;

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
        if (appointment == null || appointment.PatientId != patient.Id || appointment.Status != AppointmentStatus.Scheduled)
            return null;

        var doctors = await _unitOfWork.Doctors.GetAllAsync();
        var doctor = doctors.FirstOrDefault(candidate => candidate.Id == appointment.DoctorId);
        if (doctor == null)
            return null;

        var specializations = await _unitOfWork.MedicalSpecializations.GetAllAsync();
        var specialization = specializations.FirstOrDefault(item => item.Id == doctor.SpecializationId);

        return new AppointmentRescheduleData(
            appointment.Id,
            doctor.Id,
            $"{doctor.FirstName} {doctor.LastName}".Trim(),
            specialization?.Name ?? "General care",
            appointment.AppointmentDateTime,
            appointment.PaymentMethod,
            appointment.PaymentStatus);
    }

    public async Task<AppointmentOperationResult> RescheduleAppointmentAsync(
        int appointmentId,
        string patientUserId,
        DateTime newDateTime)
    {
        var patients = await _unitOfWork.Patients.GetAllAsync();
        var patient = patients.FirstOrDefault(candidate => candidate.UserId == patientUserId);
        if (patient == null)
            return new AppointmentOperationResult(AppointmentOperationCode.PatientNotFound);

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
        if (appointment == null || appointment.PatientId != patient.Id)
            return new AppointmentOperationResult(AppointmentOperationCode.AppointmentNotFound);
        if (appointment.Status != AppointmentStatus.Scheduled)
            return new AppointmentOperationResult(AppointmentOperationCode.InvalidStatus);
        if (newDateTime < DateTime.Now)
            return new AppointmentOperationResult(AppointmentOperationCode.InvalidAppointmentDateTime);

        var doctors = await _unitOfWork.Doctors.GetAllAsync();
        var doctor = doctors.FirstOrDefault(candidate => candidate.Id == appointment.DoctorId);
        if (doctor == null)
            return new AppointmentOperationResult(AppointmentOperationCode.DoctorNotFound);

        if (!IsWithinDoctorSchedule(doctor, newDateTime))
            return new AppointmentOperationResult(AppointmentOperationCode.InvalidAppointmentDateTime);

        var appointments = await _unitOfWork.Appointments.GetAllAsync();
        var newAppointmentEnd = newDateTime.AddMinutes(30);
        var hasConflict = appointments.Any(other =>
            other.Id != appointment.Id &&
            other.Status != AppointmentStatus.Cancelled &&
            newDateTime < other.AppointmentDateTime.AddMinutes(30) &&
            other.AppointmentDateTime < newAppointmentEnd &&
            (other.DoctorId == appointment.DoctorId || other.PatientId == patient.Id));
        if (hasConflict)
            return new AppointmentOperationResult(AppointmentOperationCode.Conflict);

        appointment.AppointmentDateTime = newDateTime;
        _unitOfWork.Appointments.Update(appointment);
        try
        {
            await _unitOfWork.SaveAsync();
        }
        catch (DbUpdateException)
        {
            return new AppointmentOperationResult(AppointmentOperationCode.Conflict);
        }

        var formattedAppointmentDateTime = FormatAppointmentDateTime(newDateTime);

        return new AppointmentOperationResult(
            AppointmentOperationCode.Success,
            AppointmentStatus.Scheduled,
            DoctorUserId: doctor.UserId,
            PatientUserId: patient.UserId,
            ActorFullName: $"{patient.FirstName} {patient.LastName}".Trim(),
            AppointmentDateTime: formattedAppointmentDateTime);
    }

    public async Task<AppointmentOperationResult> BookAppointmentAsync(
        string patientUserId,
        int doctorId,
        DateTime appointmentDateTime,
        string? notes,
        string? paymentMethod)
    {
        var normalizedPaymentMethod = paymentMethod == "Online" ? "Online" : "Offline";
        if (appointmentDateTime < DateTime.Now)
            return new AppointmentOperationResult(AppointmentOperationCode.PastDate);

        var patients = await _unitOfWork.Patients.GetAllAsync();
        var patient = patients.FirstOrDefault(candidate => candidate.UserId == patientUserId);
        if (patient == null)
            return new AppointmentOperationResult(AppointmentOperationCode.PatientNotFound);

        var doctors = await _unitOfWork.Doctors.GetAllAsync();
        var doctor = doctors.FirstOrDefault(candidate => candidate.Id == doctorId);
        if (doctor == null)
            return new AppointmentOperationResult(AppointmentOperationCode.DoctorNotFound);

        if (!IsWithinDoctorSchedule(doctor, appointmentDateTime))
            return new AppointmentOperationResult(AppointmentOperationCode.InvalidAppointmentDateTime);

        var appointments = await _unitOfWork.Appointments.GetAllAsync();
        var hasConflict = appointments.Any(appointment =>
            (appointment.DoctorId == doctorId || appointment.PatientId == patient.Id) &&
            appointment.AppointmentDateTime == appointmentDateTime &&
            appointment.Status != AppointmentStatus.Cancelled);
        if (hasConflict)
            return new AppointmentOperationResult(AppointmentOperationCode.Conflict);

        var appointment = new Appointment
        {
            DoctorId = doctorId,
            PatientId = patient.Id,
            AppointmentDateTime = appointmentDateTime,
            Notes = notes ?? string.Empty,
            Status = AppointmentStatus.Scheduled,
            PaymentMethod = normalizedPaymentMethod,
            PaymentStatus = normalizedPaymentMethod == "Online" ? "Paid Online" : "Pay at Clinic"
        };
        await _unitOfWork.Appointments.AddAsync(appointment);
        try
        {
            await _unitOfWork.SaveAsync();
        }
        catch (DbUpdateException)
        {
            return new AppointmentOperationResult(AppointmentOperationCode.Conflict);
        }

        var formattedAppointmentDateTime = FormatAppointmentDateTime(appointmentDateTime);

        return new AppointmentOperationResult(
            AppointmentOperationCode.Success,
            AppointmentStatus.Scheduled,
            DoctorUserId: doctor.UserId,
            PatientUserId: patient.UserId,
            ActorFullName: $"{patient.FirstName} {patient.LastName}",
            AppointmentDateTime: formattedAppointmentDateTime);
    }

    public async Task<IReadOnlyList<Appointment>> GetAppointmentsForDoctorAsync(int doctorId)
    {
        var appointments = (await _unitOfWork.Appointments.GetAllAsync())
            .Where(appointment => appointment.DoctorId == doctorId)
            .ToList();
        var patients = await _unitOfWork.Patients.GetAllAsync();

        foreach (var appointment in appointments)
            appointment.Patient = patients.FirstOrDefault(patient => patient.Id == appointment.PatientId);

        return appointments
            .OrderBy(appointment => appointment.AppointmentDateTime)
            .ToList();
    }

    public async Task<AppointmentOperationResult> UpdateAppointmentStatusAsync(
        string doctorUserId,
        int appointmentId,
        AppointmentStatus status)
    {
        var doctors = await _unitOfWork.Doctors.GetAllAsync();
        var doctor = doctors.FirstOrDefault(candidate => candidate.UserId == doctorUserId);
        if (doctor == null)
            return new AppointmentOperationResult(AppointmentOperationCode.DoctorNotFound);

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
        if (appointment == null || appointment.DoctorId != doctor.Id)
            return new AppointmentOperationResult(AppointmentOperationCode.AppointmentNotFound);

        var patients = await _unitOfWork.Patients.GetAllAsync();
        var patient = patients.FirstOrDefault(candidate => candidate.Id == appointment.PatientId);
        if (patient == null)
            return new AppointmentOperationResult(AppointmentOperationCode.AppointmentNotFound);

        if (appointment.Status != AppointmentStatus.Scheduled ||
            status is not (AppointmentStatus.Completed or AppointmentStatus.Cancelled))
        {
            return new AppointmentOperationResult(AppointmentOperationCode.InvalidStatus);
        }

        appointment.Status = status;
        _unitOfWork.Appointments.Update(appointment);
        await _unitOfWork.SaveAsync();

        return new AppointmentOperationResult(
            AppointmentOperationCode.Success,
            status,
            DoctorUserId: doctor.UserId,
            PatientUserId: patient.UserId,
            ActorFullName: $"{doctor.FirstName} {doctor.LastName}",
            AppointmentDateTime: FormatAppointmentDateTime(appointment.AppointmentDateTime));
    }

    public async Task<AppointmentOperationResult> CancelAppointmentAsync(string patientUserId, int appointmentId)
    {
        var patients = await _unitOfWork.Patients.GetAllAsync();
        var patient = patients.FirstOrDefault(candidate => candidate.UserId == patientUserId);
        if (patient == null)
            return new AppointmentOperationResult(AppointmentOperationCode.PatientNotFound);

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
        if (appointment == null || appointment.PatientId != patient.Id)
            return new AppointmentOperationResult(AppointmentOperationCode.AppointmentNotFound);

        var doctors = await _unitOfWork.Doctors.GetAllAsync();
        var doctor = doctors.FirstOrDefault(candidate => candidate.Id == appointment.DoctorId);
        if (doctor == null)
            return new AppointmentOperationResult(AppointmentOperationCode.DoctorNotFound);

        if (appointment.Status != AppointmentStatus.Scheduled)
            return new AppointmentOperationResult(AppointmentOperationCode.InvalidStatus);

        appointment.Status = AppointmentStatus.Cancelled;
        _unitOfWork.Appointments.Update(appointment);
        await _unitOfWork.SaveAsync();

        var formattedAppointmentDateTime = FormatAppointmentDateTime(appointment.AppointmentDateTime);

        return new AppointmentOperationResult(
            AppointmentOperationCode.Success,
            AppointmentStatus.Cancelled,
            DoctorUserId: doctor.UserId,
            PatientUserId: patient.UserId,
            ActorFullName: $"{patient.FirstName} {patient.LastName}",
            AppointmentDateTime: formattedAppointmentDateTime);
    }

    private static string FormatAppointmentDateTime(DateTime appointmentDateTime) =>
        appointmentDateTime.ToString("f", System.Globalization.CultureInfo.InvariantCulture);

    private static bool IsWithinDoctorSchedule(Doctor doctor, DateTime appointmentDateTime)
    {
        var days = doctor.AvailableDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var appointmentTime = appointmentDateTime.TimeOfDay;
        return days.Contains(appointmentDateTime.DayOfWeek.ToString(), StringComparer.Ordinal) &&
               appointmentTime >= doctor.StartTime &&
               appointmentTime.Add(TimeSpan.FromMinutes(30)) <= doctor.EndTime &&
               appointmentTime.Minutes % 30 == 0 && appointmentTime.Seconds == 0;
    }
}
