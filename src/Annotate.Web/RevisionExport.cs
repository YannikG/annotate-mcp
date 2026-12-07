using System.IO.Compression;
using System.Text;

using Annotate.Markdown;
using Annotate.Plans.Application;

namespace Annotate.Web;

public sealed record RevisionFile(string FileName, string ContentType, byte[] Bytes);

/// <summary>
/// A revision's stored Markdown as a file to save. Without stored images it is <c>{name}.md</c>, byte for byte.
/// With them it is <c>{name}.zip</c>: the Markdown, with each stored image destination pointing at
/// <c>images/{imageId}-v{n}.{ext}</c>, and those image files. Annotations are not part of it.
/// </summary>
public static class RevisionExport
{
    public const string MarkdownType = "text/markdown;charset=utf-8";

    public const string ZipType = "application/zip";

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public static async Task<ReportDownload> SaveAsync(
        IReportScript report,
        IServiceProvider services,
        string name,
        string markdown)
    {
        RevisionFile file = Build(name, markdown, await ImageSources.FilesAsync(services, markdown, CancellationToken.None));
        return await report.DownloadFileAsync(file.Bytes, file.FileName, file.ContentType);
    }

    public static RevisionFile Build(string name, string markdown, IReadOnlyDictionary<string, ImageFile> images)
    {
        Dictionary<string, string> paths = new(StringComparer.Ordinal);
        foreach (string destination in images.Keys)
        {
            if (ImageReference.TryPin(destination, out string imageId, out int version))
            {
                paths[destination] = $"images/{imageId}-v{version}.{Extension(images[destination].MediaType)}";
            }
        }

        if (paths.Count == 0)
        {
            return new RevisionFile(name + ".md", MarkdownType, Utf8.GetBytes(markdown));
        }

        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(archive, name + ".md", Utf8.GetBytes(Rewrite(markdown, paths)));
            HashSet<string> written = new(StringComparer.Ordinal);
            foreach ((string destination, string path) in paths.OrderBy(pair => pair.Value, StringComparer.Ordinal))
            {
                if (written.Add(path))
                {
                    Add(archive, path, images[destination].Bytes);
                }
            }
        }

        return new RevisionFile(name + ".zip", ZipType, stream.ToArray());
    }

    // Rewrites only the destination inside each image's own source span, so a reference quoted in a code
    // fence or in plain text stays as written.
    private static string Rewrite(string markdown, Dictionary<string, string> paths)
    {
        if (PlanMarkdown.Parse(markdown) is not ParseOutcome.Ok ok)
        {
            return markdown;
        }

        StringBuilder text = new(markdown.Length);
        int copied = 0;
        foreach (ImageInline image in ImageReference.Images(ok.Document).OrderBy(image => image.Start))
        {
            string destination = image.Destination!;
            if (!paths.TryGetValue(destination, out string? path))
            {
                continue;
            }

            int end = image.End - 1;
            while (end > image.Start && char.IsWhiteSpace(markdown[end - 1]))
            {
                end--;
            }

            int start = end - destination.Length;
            if (start < copied || string.CompareOrdinal(markdown, start, destination, 0, destination.Length) != 0)
            {
                continue;
            }

            text.Append(markdown, copied, start - copied).Append(path);
            copied = end;
        }

        return text.Append(markdown, copied, markdown.Length - copied).ToString();
    }

    private static void Add(ZipArchive archive, string path, byte[] bytes)
    {
        using Stream entry = archive.CreateEntry(path, CompressionLevel.Optimal).Open();
        entry.Write(bytes);
    }

    private static string Extension(string mediaType) => mediaType switch
    {
        "image/jpeg" => "jpg",
        "image/png" => "png",
        "image/gif" => "gif",
        "image/webp" => "webp",
        _ => "bin",
    };
}