using MediCare.Data.Entities;

namespace MediCare.Services;

public interface IRegistrationService
{
    Task<IReadOnlyList<MedicalSpecialization>> GetSpecializationsAsync();
    Task<RegistrationValidationResult> ValidateRegistrationAsync(
        string? nationalId,
        string role,
        int? specializationId,
        decimal consultationFee,
        TimeSpan startTime,
        TimeSpan endTime,
        IReadOnlyCollection<string>? availableDays);
    Task CreateProfileAsync(
        string userId,
        string role,
        string firstName,
        string lastName,
        int? specializationId,
        decimal consultationFee,
        TimeSpan startTime,
        TimeSpan endTime,
        IReadOnlyCollection<string>? availableDays);
}
