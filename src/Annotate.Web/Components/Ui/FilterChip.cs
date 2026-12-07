namespace Annotate.Web.Components.Ui;

/// <summary>One status filter. <paramref name="Key"/> is its <c>data-filter</c> hook and the value raised on choose.</summary>
public sealed record FilterChip(string Key, string Label, int Count);