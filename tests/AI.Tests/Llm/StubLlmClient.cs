using AI.Application.Llm;

namespace AI.Tests.Llm;

public sealed class StubLlmClient : ILlmClient
{
    private readonly Func<LlmRequest, CancellationToken, Task<LlmResponse>> _handler;

    public StubLlmClient(Func<LlmRequest, CancellationToken, Task<LlmResponse>> handler)
    {
        _handler = handler;
    }

    public Task<LlmResponse> CompleteAsync(
        LlmRequest request,
        CancellationToken cancellationToken = default)
    {
        return _handler(request, cancellationToken);
    }
}
