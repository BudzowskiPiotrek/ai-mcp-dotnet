using AI.Application.Llm.Dto;
using AI.Application.Llm;

namespace AI.Tests.Llm;

public sealed class FakeLlmClient : ILlmClient
{
    public LlmRequestDto? LastRequest { get; private set; }

    public Task<LlmResponseDto> CompleteAsync(LlmRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LastRequest = request;

        return Task.FromResult(new LlmResponseDto($"Response to: {request.Prompt}"));
    }
}
