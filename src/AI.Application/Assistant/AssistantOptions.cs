namespace AI.Application.Assistant;

public sealed class AssistantOptions
{
    public const string SectionName = "Assistant";

    public int MaxToolIterations { get; set; } = 4;
}
