using Annotate.Markdown;

namespace Annotate.Web.Components.Review;

/// <summary>
/// A revision's numbers and the page they link within. Citation, cross-reference, and contents links carry the
/// page path before the fragment because the app's base href is the site root.
/// </summary>
public sealed record NumberLinks(Numbering Numbers, string PagePath)
{
    public string Href(string anchor) => PagePath + "#" + anchor;
}

/// <summary>The element ids of numbered targets, shared by the page and the downloaded report.</summary>
public static class NumberAnchors
{
    public const string Section = "references";

    public static string Reference(int number) => $"ref-{number}";

    public static string Figure(int number) => $"fig-{number}";

    public static string Table(int number) => $"tab-{number}";

    public static string Of(CaptionKind kind, int number) => kind == CaptionKind.Figure ? Figure(number) : Table(number);

    /// <summary>The page address without its fragment, as a root-relative path.</summary>
    public static string PagePath(Microsoft.AspNetCore.Components.NavigationManager navigation)
    {
        string relative = navigation.ToBaseRelativePath(navigation.Uri);
        int hash = relative.IndexOf('#', StringComparison.Ordinal);
        return "/" + (hash >= 0 ? relative[..hash] : relative);
    }
}