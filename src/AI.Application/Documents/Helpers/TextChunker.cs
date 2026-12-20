namespace AI.Application.Documents.Helpers;

public static class TextChunker
{
    public static IReadOnlyList<string> Split(string text, int chunkSize, int overlap)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (chunkSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(chunkSize), "Chunk size must be greater than zero.");
        }

        if (overlap < 0 || overlap >= chunkSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(overlap),
                "Chunk overlap must be greater than or equal to zero and less than chunk size.");
        }

        var chunks = new List<string>();
        var length = text.Length;
        var start = 0;

        while (start < length)
        {
            while (start < length && char.IsWhiteSpace(text[start]))
            {
                start++;
            }

            if (start >= length)
            {
                break;
            }

            var maxEnd = Math.Min(start + chunkSize, length);
            var end = maxEnd;

            if (maxEnd < length)
            {
                var searchFrom = start + (chunkSize / 2);

                for (var index = maxEnd - 1; index >= searchFrom; index--)
                {
                    if (char.IsWhiteSpace(text[index]))
                    {
                        end = index;
                        break;
                    }
                }
            }

            while (end > start && char.IsWhiteSpace(text[end - 1]))
            {
                end--;
            }

            if (end <= start)
            {
                end = maxEnd;
            }

            var chunk = text[start..end].Trim();

            if (chunk.Length > 0)
            {
                chunks.Add(chunk);
            }

            if (end >= length)
            {
                break;
            }

            var nextStart = end - overlap;
            start = nextStart > start ? nextStart : start + 1;
        }

        return chunks;
    }
}
