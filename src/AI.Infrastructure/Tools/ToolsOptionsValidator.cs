using AI.Application.Tools;
using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Tools;

public sealed class ToolsOptionsValidator : IValidateOptions<ToolsOptions>
{
    public ValidateOptionsResult Validate(string? name, ToolsOptions options)
    {
        var failures = new List<string>();
        var enabledTools = options.Enabled ?? [];
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var toolName in enabledTools)
        {
            if (string.IsNullOrWhiteSpace(toolName))
            {
                failures.Add("Tools:Enabled cannot contain empty tool names.");
                continue;
            }

            if (!string.Equals(toolName, toolName.Trim(), StringComparison.Ordinal))
            {
                failures.Add($"Tools:Enabled tool name '{toolName}' cannot contain leading or trailing whitespace.");
                continue;
            }

            if (!seen.Add(toolName))
            {
                failures.Add($"Tools:Enabled contains duplicate tool name '{toolName}'.");
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
