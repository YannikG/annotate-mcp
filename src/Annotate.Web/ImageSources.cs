using Annotate.Plans.Application;

namespace Annotate.Web;

internal static class ImageSources
{
    public static async Task<IReadOnlyDictionary<string, string>> ForAsync(
        IServiceProvider services,
        string markdown,
        CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<string, ImageFile> files = await FilesAsync(services, markdown, cancellationToken);
        Dictionary<string, string> sources = new(StringComparer.Ordinal);
        foreach ((string destination, ImageFile file) in files)
        {
            sources[destination] = "data:" + file.MediaType + ";base64," + Convert.ToBase64String(file.Bytes);
        }

        return sources;
    }

    public static async Task<IReadOnlyDictionary<string, ImageFile>> FilesAsync(
        IServiceProvider services,
        string markdown,
        CancellationToken cancellationToken)
    {
        IImages? images = services.GetService<IImages>();
        return images is null
            ? new Dictionary<string, ImageFile>()
            : await images.ReferencedAsync(markdown, cancellationToken);
    }
}