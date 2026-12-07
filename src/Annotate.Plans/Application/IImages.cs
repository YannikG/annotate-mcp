namespace Annotate.Plans.Application;

public interface IImages
{
    Task<ImageOutcome> AddAsync(AddImage request, CancellationToken cancellationToken);

    Task<ImageFile?> ReadAsync(string imageId, int version, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, ImageFile>> ReferencedAsync(string markdown, CancellationToken cancellationToken);

    Task SweepAsync(CancellationToken cancellationToken);
}