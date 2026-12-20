namespace AI.Infrastructure.Llm;

public sealed class OpenAiLlmOptions
{
    public const string SectionName = "Llm:OpenAi";

    public string BaseUrl { get; set; } = "https://api.openai.com/v1/";

    public string Model { get; set; } = "gpt-4o-mini";

    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60; // 1-300

    public int MaxOutputTokens { get; set; } = 1024; // 1-100000
}
