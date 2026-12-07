namespace Annotate.Web.Components.Ui;

/// <summary>One overflow menu entry. <paramref name="Key"/> becomes its <c>data-{Key}</c> hook and the value raised on choose.</summary>
public sealed record MenuItem(string Key, string Label, bool Destructive = false);