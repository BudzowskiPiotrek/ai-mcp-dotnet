namespace AI.Application.Llm.Dto;

public sealed record LlmRequestDto(
    IReadOnlyList<LlmMessageDto> Messages,
    IReadOnlyList<LlmToolDto>? Tools = null)
{
    // Compatibility constructor: remove after test part
    public LlmRequestDto(string prompt, string? systemPrompt = null)
        : this(BuildMessages(prompt, systemPrompt))
    {
    }

    // Compatibility properties: remove after test part
    public string Prompt => Messages.LastOrDefault(
        message => message.Role == LlmRole.User)?.Content ?? string.Empty;

    public string? SystemPrompt => Messages.FirstOrDefault(
        message => message.Role == LlmRole.System)?.Content;

    // Compatibility helper: remove after test part
    private static IReadOnlyList<LlmMessageDto> BuildMessages(
        string prompt,
        string? systemPrompt)
    {
        var messages = new List<LlmMessageDto>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new LlmMessageDto(LlmRole.System, systemPrompt));
        }

        messages.Add(new LlmMessageDto(LlmRole.User, prompt));

        return messages;
    }
}
