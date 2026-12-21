using AI.Application.Llm;
using AI.Application.Llm.Dto;

namespace AI.Tests.Llm;

public sealed class FakeLlmClient : ILlmClient
{
    public LlmRequestDto? LastRequest { get; private set; }

    public Task<LlmResponseDto> CompleteAsync(LlmRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LastRequest = request;

        var prompt = request.Messages
            .LastOrDefault(message => message.Role == LlmRole.User)?.Content ?? string.Empty;

        return Task.FromResult(new LlmResponseDto($"Response to: {prompt}"));
    }
}
