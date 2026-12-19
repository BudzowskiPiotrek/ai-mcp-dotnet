using AI.Application.Llm.Dto;
using AI.Application.Llm;

namespace AI.Tests.Llm;

public sealed class StubLlmClient : ILlmClient
{
    private readonly Func<LlmRequestDto, CancellationToken, Task<LlmResponseDto>> _handler;

    public StubLlmClient(Func<LlmRequestDto, CancellationToken, Task<LlmResponseDto>> handler)
    {
        _handler = handler;
    }

    public Task<LlmResponseDto> CompleteAsync(
        LlmRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return _handler(request, cancellationToken);
    }
}
