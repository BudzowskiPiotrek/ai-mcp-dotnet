namespace AI.Infrastructure.Llm;

public sealed class GoogleLlmOptions
{
    public const string SectionName = "Llm:Google";

    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";

    public string Model { get; set; } = "gemini-3.5-flash";

    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60; // 1-300

    public int MaxOutputTokens { get; set; } = 1024; // 1-100000
}
