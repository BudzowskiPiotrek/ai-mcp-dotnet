using System.Text;

namespace AI.Application.Documents.Helpers;

public static class TextNormalizer
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var lines = text.Replace("\r\n", "\n")
                        .Replace('\r', '\n')
                        .Split('\n');

        var result = new List<string>(lines.Length);
        var previousWasBlank = true;

        foreach (var line in lines)
        {
            var cleaned = CollapseWhitespace(line);

            if (cleaned.Length == 0)
            {
                if (!previousWasBlank && result.Count > 0)
                {
                    result.Add(string.Empty);
                }

                previousWasBlank = true;
                continue;
            }

            result.Add(cleaned);
            previousWasBlank = false;
        }

        while (result.Count > 0 && result[^1].Length == 0)
        {
            result.RemoveAt(result.Count - 1);
        }

        return string.Join('\n', result);
    }

    private static string CollapseWhitespace(string line)
    {
        var builder = new StringBuilder(line.Length);
        var pendingSpace = false;

        foreach (var character in line)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }
}
