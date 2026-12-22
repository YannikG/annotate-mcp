namespace Annotate.Plans.Application;

/// <summary>Replaces <paramref name="OldText"/>, which must occur exactly once, with <paramref name="NewText"/>. An empty new text deletes.</summary>
public sealed record TextEdit(string OldText, string NewText);