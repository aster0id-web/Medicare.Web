namespace MediCare.Services;

public sealed record RegistrationValidationResult(
    bool IsValid,
    string? ErrorMessage = null,
    string? FieldName = null);
