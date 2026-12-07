using System.Globalization;

using Annotate.Markdown;

namespace Annotate.Plans.Application;

public static class ImageReference
{
    public const string Prefix = "annotate-image:";

    /// <summary>Whether the destination names a stored image. The scheme ignores case, as the Markdown reader does.</summary>
    public static bool IsStored(string? destination) =>
        destination is not null && destination.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    public static bool HasStored(PlanDocument document) =>
        Destinations(document).Any(IsStored);

    public static string Reference(string imageId, int version) => $"{Prefix}{imageId}/{version}";

    public static string? Source(string? destination) =>
        TryPin(destination, out string imageId, out int version) ? $"/images/{imageId}/{version}" : null;

    public static bool TryPin(string? destination, out string imageId, out int version)
    {
        imageId = "";
        version = 0;
        if (!IsStored(destination))
        {
            return false;
        }

        string rest = destination![Prefix.Length..];
        int slash = rest.LastIndexOf('/');
        if (slash <= 0 || slash == rest.Length - 1)
        {
            return false;
        }

        if (!Guid.TryParseExact(rest[..slash], "D", out Guid parsed))
        {
            return false;
        }

        string number = rest[(slash + 1)..];
        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int parsedNumber)
            || parsedNumber < 1
            || parsedNumber.ToString(CultureInfo.InvariantCulture) != number)
        {
            return false;
        }

        imageId = parsed.ToString("D");
        version = parsedNumber;
        return true;
    }

    public static List<string> Destinations(PlanDocument document) =>
        Images(document).Select(image => image.Destination!).ToList();

    /// <summary>Every image that has a destination, with the source span it was read from.</summary>
    public static List<ImageInline> Images(PlanDocument document)
    {
        List<ImageInline> found = [];
        foreach (Block block in document.Blocks)
        {
            Collect(block, found);
        }

        return found;
    }

    private static void Collect(Block block, List<ImageInline> found)
    {
        switch (block)
        {
            case HeadingBlock heading:
                Collect(heading.Inlines, found);
                break;
            case ParagraphBlock paragraph:
                Collect(paragraph.Inlines, found);
                break;
            case ListBlock list:
                Collect(list.Items, found);
                break;
            case QuoteBlock quote:
                foreach (Block child in quote.Children)
                {
                    Collect(child, found);
                }

                break;
            case TableBlock table:
                foreach (TableCell cell in table.Header)
                {
                    Collect(cell.Inlines, found);
                }

                foreach (IReadOnlyList<TableCell> row in table.Rows)
                {
                    foreach (TableCell cell in row)
                    {
                        Collect(cell.Inlines, found);
                    }
                }

                break;
            case DetailsBlock details:
                Collect(details.Summary, found);
                foreach (Block child in details.Children)
                {
                    Collect(child, found);
                }

                break;
        }
    }

    private static void Collect(IReadOnlyList<ListItem> items, List<ImageInline> found)
    {
        foreach (ListItem item in items)
        {
            Collect(item.Inlines, found);
            Collect(item.Items, found);
        }
    }

    private static void Collect(IReadOnlyList<Inline> inlines, List<ImageInline> found)
    {
        foreach (Inline inline in inlines)
        {
            switch (inline)
            {
                case ImageInline image when image.Destination is not null:
                    found.Add(image);
                    break;
                case EmphasisInline emphasis:
                    Collect(emphasis.Children, found);
                    break;
                case StrikeInline strike:
                    Collect(strike.Children, found);
                    break;
                case LinkInline link:
                    Collect(link.Children, found);
                    break;
            }
        }
    }
}