namespace MediCare.Services;

public interface IAiAssistantService
{
    Task<AiChatResponseDto> AskAsync(string message, CancellationToken cancellationToken = default);
}
