namespace Annotate.Plans.Domain;

internal static class FolderName
{
    public const int MaxLength = 100;

    public const char Separator = '/';

    public static string Clean(string? name) => (name ?? "").Trim();

    public static string? Reject(string name)
    {
        if (name.Length == 0)
        {
            return "Folder name is required.";
        }

        if (name.Length > MaxLength)
        {
            return $"Folder name is longer than {MaxLength} characters.";
        }

        return name.Contains(Separator) ? "Folder name cannot contain /." : null;
    }

    /// <summary>Splits <c>Audits/2026</c> into its names. Empty segments are dropped; null means no folder.</summary>
    public static IReadOnlyList<string>? Path(string? path)
    {
        string[] names = (path ?? "").Split(Separator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return names.Length == 0 ? null : names;
    }

    public static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}