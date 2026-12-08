namespace Annotate.Web.Components.Browse;

public enum DocumentAction
{
    Move,
    Archive,
    Restore,
    Delete,
}

/// <summary>An action chosen from a document card's More actions menu in the document list.</summary>
public sealed record DocumentRequest(DocumentAction Action, string DocumentId, string Title);