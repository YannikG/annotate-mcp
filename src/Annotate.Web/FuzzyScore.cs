namespace Annotate.Web;

/// <summary>
/// A subsequence match for the search dialog: the query's characters, whitespace ignored, appear in order in the text,
/// folded to lower case with the same invariant fold as <c>annotate_fold</c>. A match scores one point per character,
/// plus a bonus for each character that directly follows the previous match, for each character that starts a word,
/// and for a match at the very start of the text. No match is null.
/// </summary>
public static class FuzzyScore
{
    private const int Contiguous = 5;
    private const int WordStart = 8;
    private const int TextStart = 10;

    public static int? Of(string? query, string? text)
    {
        if (string.IsNullOrEmpty(query) || string.IsNullOrEmpty(text))
        {
            return null;
        }

        string needle = new([.. query.ToLowerInvariant().Where(character => !char.IsWhiteSpace(character))]);
        string haystack = text.ToLowerInvariant();
        if (needle.Length == 0)
        {
            return null;
        }

        int? best = null;
        for (int start = haystack.IndexOf(needle[0]); start >= 0; start = haystack.IndexOf(needle[0], start + 1))
        {
            int? score = FromStart(needle, haystack, start);
            if (score is null)
            {
                break;
            }

            best = Math.Max(best ?? 0, score.Value);
        }

        return best;
    }

    private static int? FromStart(string needle, string haystack, int start)
    {
        int score = 0;
        int previous = start - 2;
        foreach (char character in needle)
        {
            int position = haystack.IndexOf(character, previous + 1 < start ? start : previous + 1);
            if (position < 0)
            {
                return null;
            }

            score += 1;
            score += position == previous + 1 ? Contiguous : 0;
            score += position == 0 ? TextStart : 0;
            score += position == 0 || !char.IsLetterOrDigit(haystack[position - 1]) ? WordStart : 0;
            previous = position;
        }

        return score;
    }
}