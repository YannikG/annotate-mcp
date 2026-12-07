namespace Annotate.Markdown;

/// <summary>Reads <c>[^key]</c> citations and <c>[@fig:key]</c> / <c>[@tab:key]</c> cross-references.</summary>
internal static class MarkerReader
{
    public static bool TryRead(string source, int start, int limit, out Inline? marker)
    {
        marker = null;
        if (start + 1 >= limit || source[start] != '[')
        {
            return false;
        }

        if (source[start + 1] == '^')
        {
            if (TryKey(source, start + 2, limit, ']', out string key, out int close))
            {
                marker = new CitationInline(key, start, close + 1);
            }

            return marker is not null;
        }

        if (source[start + 1] != '@' || !TryKind(source, start + 2, limit, out CaptionKind kind))
        {
            return false;
        }

        if (TryKey(source, start + 6, limit, ']', out string target, out int end))
        {
            marker = new CrossReferenceInline(kind, target, start, end + 1);
        }

        return marker is not null;
    }

    /// <summary>A key is a letter or digit, then letters, digits, underscores, or hyphens, ended by <paramref name="close"/>.</summary>
    public static bool TryKey(string source, int start, int limit, char close, out string key, out int end)
    {
        key = "";
        end = start;
        while (end < limit && IsKeyCharacter(source[end]))
        {
            end++;
        }

        if (end == start || end >= limit || source[end] != close || !char.IsAsciiLetterOrDigit(source[start]))
        {
            return false;
        }

        key = source[start..end];
        return true;
    }

    /// <summary><c>fig:</c> or <c>tab:</c>, four characters.</summary>
    public static bool TryKind(string source, int start, int limit, out CaptionKind kind)
    {
        kind = CaptionKind.Figure;
        if (start + 4 > limit)
        {
            return false;
        }

        ReadOnlySpan<char> prefix = source.AsSpan(start, 4);
        if (prefix.SequenceEqual("fig:"))
        {
            return true;
        }

        kind = CaptionKind.Table;
        return prefix.SequenceEqual("tab:");
    }

    private static bool IsKeyCharacter(char character) =>
        char.IsAsciiLetterOrDigit(character) || character is '_' or '-';
}