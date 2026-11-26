namespace MediCare.Services;

public sealed record AiChatRequestDto(string Message);

public sealed record AiDoctorSuggestionDto(
    int DoctorId,
    string FullName,
    string SpecializationName,
    int SpecializationId);

public sealed record AiChatResponseDto(
    string Reply,
    string? RecommendedSpecialization,
    int? SpecializationId,
    List<AiDoctorSuggestionDto> SuggestedDoctors,
    string Disclaimer);
