namespace Annotate.Plans.Application;

public abstract record ImageOutcome
{
    private ImageOutcome()
    {
    }

    public sealed record Stored(string ImageId, int Version, string Reference, bool Created) : ImageOutcome;

    public sealed record Refused(string Error) : ImageOutcome;

    public sealed record ProjectArchived(string DisplayName) : ImageOutcome;

    public sealed record PlanArchived(string Title) : ImageOutcome;

    public sealed record DocumentArchived(string Title) : ImageOutcome;

    public sealed record ReadOnlyDocument(string Title) : ImageOutcome;
}