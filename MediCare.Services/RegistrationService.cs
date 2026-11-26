using MediCare.Data.Entities;
using MediCare.Data.UnitOfWork;

namespace MediCare.Services;

public sealed class RegistrationService : IRegistrationService
{
    private readonly IUnitOfWork _unitOfWork;

    public RegistrationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<MedicalSpecialization>> GetSpecializationsAsync()
    {
        var specializations = await _unitOfWork.MedicalSpecializations.GetAllAsync();
        return specializations.OrderBy(specialization => specialization.Name).ToList();
    }

    public async Task<RegistrationValidationResult> ValidateRegistrationAsync(
        string? nationalId,
        string role,
        int? specializationId,
        decimal consultationFee,
        TimeSpan startTime,
        TimeSpan endTime,
        IReadOnlyCollection<string>? availableDays)
    {
        if (nationalId is null || !System.Text.RegularExpressions.Regex.IsMatch(nationalId, @"^\d{14}$"))
        {
            return new RegistrationValidationResult(
                false,
                "National ID must be exactly 14 digits.",
                "Input.NationalId");
        }

        if (role == "Doctor" && (consultationFee is < 100 or > 5000))
            return new RegistrationValidationResult(false, "Consultation fee must be between 100 and 5000 EGP.", "Input.ConsultationFee");

        if (role == "Doctor" && (startTime < TimeSpan.Zero || endTime > TimeSpan.FromDays(1) || startTime >= endTime))
            return new RegistrationValidationResult(false, "End time must be later than start time.", "Input.EndTime");

        if (role == "Doctor" && !IsValidDays(availableDays))
            return new RegistrationValidationResult(false, "Select at least one valid available day.", "Input.AvailableDays");

        if (await _unitOfWork.ApplicationUserNationalIdExistsAsync(nationalId))
        {
            return new RegistrationValidationResult(
                false,
                "This National ID is already registered.",
                "Input.NationalId");
        }

        if (role is not ("Patient" or "Doctor"))
            return new RegistrationValidationResult(false, "Select a valid account type.", "Input.Role");

        if (role == "Doctor" &&
            (!specializationId.HasValue ||
             !(await _unitOfWork.MedicalSpecializations.GetAllAsync())
                 .Any(specialization => specialization.Id == specializationId.Value)))
        {
            return new RegistrationValidationResult(
                false,
                "Select a valid specialization.",
                "Input.SpecializationId");
        }

        return new RegistrationValidationResult(true);
    }

    public async Task CreateProfileAsync(
        string userId,
        string role,
        string firstName,
        string lastName,
        int? specializationId,
        decimal consultationFee,
        TimeSpan startTime,
        TimeSpan endTime,
        IReadOnlyCollection<string>? availableDays)
    {
        if (role == "Patient")
        {
            await _unitOfWork.Patients.AddAsync(new Patient
            {
                UserId = userId,
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = DateTime.Today
            });
        }
        else if (role == "Doctor" && specializationId.HasValue)
        {
            await _unitOfWork.Doctors.AddAsync(new Doctor
            {
                UserId = userId,
                FirstName = firstName,
                LastName = lastName,
                SpecializationId = specializationId.Value,
                ConsultationFee = consultationFee,
                StartTime = startTime,
                EndTime = endTime,
                AvailableDays = string.Join(',', availableDays!)
            });
        }
        else
        {
            throw new ArgumentException("A supported role and valid Doctor specialization are required.");
        }

        await _unitOfWork.SaveAsync();
    }

    private static bool IsValidDays(IReadOnlyCollection<string>? days)
    {
        var validDays = Enum.GetNames<DayOfWeek>();
        return days is { Count: > 0 } && days.All(day => validDays.Contains(day, StringComparer.Ordinal));
    }
}
