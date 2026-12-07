using System.Runtime.CompilerServices;

using Annotate.Markdown;

namespace Annotate.Web.Components.Review;

// The toolbar, contents, and plan text all render the same revision string, often on every keystroke.
// Keyed by string identity, an entry lives exactly as long as the revision text it was parsed from.
public static class ParsedPlans
{
    private static readonly ConditionalWeakTable<string, ParseOutcome> Parsed = new();

    public static ParseOutcome Of(string markdown) =>
        Parsed.GetValue(markdown, static text => PlanMarkdown.Parse(text));
}