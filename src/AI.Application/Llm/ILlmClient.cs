using AI.Application.Llm.Dto;

namespace AI.Application.Llm;

public interface ILlmClient
{
    Task<LlmResponseDto> CompleteAsync(LlmRequestDto request, CancellationToken cancellationToken = default);
}
