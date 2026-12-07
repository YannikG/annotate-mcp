namespace Annotate.Plans.Domain;

internal sealed class StoredImage
{
    public string Id { get; private set; }

    public string? PlanId { get; private set; }

    public string? DocumentId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public StoredImage(string id, string? planId, string? documentId, DateTimeOffset createdAt)
    {
        Id = id;
        PlanId = planId;
        DocumentId = documentId;
        CreatedAt = createdAt;
    }

    private StoredImage()
    {
        Id = "";
    }
}