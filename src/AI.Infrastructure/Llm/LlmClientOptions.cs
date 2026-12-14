namespace AI.Infrastructure.Llm;

public sealed class LlmClientOptions
{
    public const string SectionName = "Llm";

    public int TimeoutSeconds { get; set; } = 60; // 1-300

    public int MaxOutputTokens { get; set; } = 1024; // 1-100000
}
