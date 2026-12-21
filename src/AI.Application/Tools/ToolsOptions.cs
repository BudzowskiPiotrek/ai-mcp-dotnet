namespace AI.Application.Tools;

public sealed class ToolsOptions
{
    public const string SectionName = "Tools";

    public string[] Enabled { get; set; } = [];
}
