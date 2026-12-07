using Annotate.Markdown;
using Annotate.Web.Components.Review;

namespace Annotate.Web;

/// <summary>The lines a submit result adds for reference definitions that nothing cites. They warn; they do not refuse.</summary>
internal static class ReferenceWarnings
{
    public static string Append(string result, string markdown)
    {
        if (ParsedPlans.Of(markdown) is not ParseOutcome.Ok ok || ok.Document.Numbers.Unused.Count == 0)
        {
            return result;
        }

        IEnumerable<string> lines = ok.Document.Numbers.Unused.Select(key =>
            $"Warning: reference [^{key}] is defined but never cited. It is listed under References without a number.");
        return result + "\n\n" + string.Join("\n", lines);
    }
}