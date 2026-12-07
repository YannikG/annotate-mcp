using Annotate.Plans.Application;

namespace Annotate.Web.Components.Browse;

/// <summary>The one mapping from a section or line change to its hook, letter, and label.</summary>
internal static class SectionChanges
{
    public static string Key(SectionChange change) => change switch
    {
        SectionChange.Added => "added",
        SectionChange.Modified => "modified",
        SectionChange.Deleted => "deleted",
        _ => "unchanged",
    };

    public static string Letter(SectionChange change) => change switch
    {
        SectionChange.Added => "A",
        SectionChange.Modified => "M",
        SectionChange.Deleted => "D",
        _ => "U",
    };

    public static string Label(SectionChange change) => change switch
    {
        SectionChange.Added => "Added",
        SectionChange.Modified => "Modified",
        SectionChange.Deleted => "Deleted",
        _ => "Unchanged",
    };

    public static string Key(LineChange change) => change switch
    {
        LineChange.Added => "added",
        LineChange.Removed => "removed",
        LineChange.Modified => "modified",
        LineChange.Empty => "empty",
        _ => "unchanged",
    };
}