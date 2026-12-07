namespace Annotate.Web;

public interface IImageHost
{
    Task<string> AddAsync(
        string? contentBase64,
        string? mediaType,
        string? planId,
        string? documentId,
        string? imageId,
        bool newVersion,
        CancellationToken cancellationToken);
}