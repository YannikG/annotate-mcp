namespace Annotate.Markdown;

/// <summary>Turns a bare http or https URL in a reference entry's text into a link over the same span.</summary>
internal static class BareLinks
{
    private static readonly string[] Schemes = ["https://", "http://"];

    public static IReadOnlyList<Inline> Link(string source, IReadOnlyList<Inline> inlines)
    {
        List<Inline> result = [];
        foreach (Inline inline in inlines)
        {
            if (inline is not TextInline text)
            {
                result.Add(inline);
                continue;
            }

            int cursor = text.Start;
            while (TryFind(source, cursor, text.End, out int start, out int end))
            {
                if (start > cursor)
                {
                    result.Add(new TextInline(cursor, start));
                }

                result.Add(new LinkInline([new TextInline(start, end)], source[start..end], start, end));
                cursor = end;
            }

            if (cursor < text.End)
            {
                result.Add(new TextInline(cursor, text.End));
            }
        }

        return result;
    }

    private static bool TryFind(string source, int from, int limit, out int start, out int end)
    {
        while (true)
        {
            start = -1;
            end = -1;
            foreach (string scheme in Schemes)
            {
                int found = source.IndexOf(scheme, from, limit - from, StringComparison.OrdinalIgnoreCase);
                if (found >= 0 && (start < 0 || found < start))
                {
                    start = found;
                }
            }

            if (start < 0)
            {
                return false;
            }

            end = start;
            while (end < limit && !char.IsWhiteSpace(source[end]) && source[end] is not ('<' or '>' or '"'))
            {
                end++;
            }

            // Sentence punctuation after a URL, and a closing bracket the URL did not open, are not part of it.
            while (end > start && (source[end - 1] is '.' or ',' or ';' or ':' or '!' or '?' or '\''
                || (source[end - 1] is ')' && Count(source, start, end, '(') < Count(source, start, end, ')'))
                || (source[end - 1] is ']' && Count(source, start, end, '[') < Count(source, start, end, ']'))))
            {
                end--;
            }

            int schemeLength = source[start + 4] is 's' or 'S' ? 8 : 7;
            if (end > start + schemeLength)
            {
                return true;
            }

            from = start + schemeLength;
        }
    }

    private static int Count(string source, int start, int end, char character)
    {
        int count = 0;
        for (int index = start; index < end; index++)
        {
            if (source[index] == character)
            {
                count++;
            }
        }

        return count;
    }
}