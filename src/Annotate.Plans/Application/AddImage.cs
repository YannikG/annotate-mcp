namespace Annotate.Plans.Application;

public sealed record AddImage(
    string? ContentBase64,
    string? MediaType,
    string? PlanId,
    string? DocumentId,
    string? ImageId,
    bool NewVersion);