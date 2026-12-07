using System.IO.Compression;
using System.Text;

using Annotate.Plans.Application;
using Annotate.Web;

namespace Annotate.Web.Tests;

public sealed class RevisionExportTests
{
    private const string Diagram = "0b6a5c1e-3f2d-4c8e-9a71-5d2b8e4f6a10";

    private const string Photo = "7e1d9c2b-6a4f-4b3e-8d5c-2f9a1b7e3c40";

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 1];

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 2];

    private static readonly byte[] Webp = [0x52, 0x49, 0x46, 0x46, 3];

    [Fact]
    public void RevisionWithoutStoredImagesIsTheStoredMarkdownByteForByte()
    {
        const string markdown = "# Größe\n\nÜber – done. ![remote](https://example.com/a.png)\n";

        RevisionFile file = RevisionExport.Build("plan", markdown, new Dictionary<string, ImageFile>());

        Assert.Equal("plan.md", file.FileName);
        Assert.Equal("text/markdown;charset=utf-8", file.ContentType);
        Assert.Equal(Encoding.UTF8.GetBytes(markdown), file.Bytes);
        Assert.NotEqual(0xEF, file.Bytes[0]);
    }

    [Fact]
    public void DocumentRevisionIsNamedAfterTheDocument()
    {
        RevisionFile file = RevisionExport.Build("document", "# Audit\n", new Dictionary<string, ImageFile>());

        Assert.Equal("document.md", file.FileName);
        Assert.Equal(Encoding.UTF8.GetBytes("# Audit\n"), file.Bytes);
    }

    [Fact]
    public void StoredImagesGoIntoAZipAndTheirReferencesPointAtTheFiles()
    {
        string first = ImageReference.Reference(Diagram, 1);
        string twelfth = ImageReference.Reference(Diagram, 12);
        string photo = ImageReference.Reference(Photo, 3);
        string missing = ImageReference.Reference("9d3e2f1a-0b4c-4d5e-8f6a-7b8c9d0e1f2a", 1);
        string markdown =
            $"# Picture\n\n![first]({first})\n\n- ![later]( {twelfth} ) twice ![again]({twelfth})\n\n" +
            $"| Shot |\n| --- |\n| ![photo]({photo}) |\n\n![gone]({missing})\n\n```text\n{first}\n```\n";
        Dictionary<string, ImageFile> images = new()
        {
            [first] = new ImageFile(Png, "image/png"),
            [twelfth] = new ImageFile(Jpeg, "image/jpeg"),
            [photo] = new ImageFile(Webp, "image/webp"),
        };

        RevisionFile file = RevisionExport.Build("plan", markdown, images);

        Assert.Equal("plan.zip", file.FileName);
        Assert.Equal("application/zip", file.ContentType);
        using ZipArchive archive = new(new MemoryStream(file.Bytes), ZipArchiveMode.Read);
        Assert.Equal(
            ["plan.md", $"images/{Diagram}-v1.png", $"images/{Diagram}-v12.jpg", $"images/{Photo}-v3.webp"],
            archive.Entries.Select(entry => entry.FullName));
        Assert.Equal(Encoding.UTF8.GetBytes(
            $"# Picture\n\n![first](images/{Diagram}-v1.png)\n\n" +
            $"- ![later]( images/{Diagram}-v12.jpg ) twice ![again](images/{Diagram}-v12.jpg)\n\n" +
            $"| Shot |\n| --- |\n| ![photo](images/{Photo}-v3.webp) |\n\n![gone]({missing})\n\n```text\n{first}\n```\n"),
            Read(archive, "plan.md"));
        Assert.Equal(Png, Read(archive, $"images/{Diagram}-v1.png"));
        Assert.Equal(Jpeg, Read(archive, $"images/{Diagram}-v12.jpg"));
        Assert.Equal(Webp, Read(archive, $"images/{Photo}-v3.webp"));
    }

    [Fact]
    public void ImagesInsideQuotesDetailsNestedListsAndLinksAreRewritten()
    {
        string reference = ImageReference.Reference(Diagram, 4);
        string path = $"images/{Diagram}-v4.png";
        const string Shape =
            "> ![quoted]({0})\n\n<details>\n<summary>![summary]({0})</summary>\n\n![inside]({0})\n</details>\n\n" +
            "- outer\n  - ![nested]({0})\n\n[![linked]({0})](https://example.com)\n";

        RevisionFile file = RevisionExport.Build(
            "plan", string.Format(null, Shape, reference), new Dictionary<string, ImageFile> { [reference] = new(Png, "image/png") });

        using ZipArchive archive = new(new MemoryStream(file.Bytes), ZipArchiveMode.Read);
        Assert.Equal(string.Format(null, Shape, path), Encoding.UTF8.GetString(Read(archive, "plan.md")));
    }

    [Theory]
    [InlineData("image/png", "png")]
    [InlineData("image/jpeg", "jpg")]
    [InlineData("image/gif", "gif")]
    [InlineData("image/webp", "webp")]
    public void ImageFileExtensionFollowsItsMediaType(string mediaType, string extension)
    {
        string reference = ImageReference.Reference(Diagram, 2);

        RevisionFile file = RevisionExport.Build(
            "document", $"![a]({reference})\n", new Dictionary<string, ImageFile> { [reference] = new([1], mediaType) });

        using ZipArchive archive = new(new MemoryStream(file.Bytes), ZipArchiveMode.Read);
        Assert.Equal(["document.md", $"images/{Diagram}-v2.{extension}"], archive.Entries.Select(entry => entry.FullName));
        Assert.Equal($"![a](images/{Diagram}-v2.{extension})\n", Encoding.UTF8.GetString(Read(archive, "document.md")));
    }

    private static byte[] Read(ZipArchive archive, string name)
    {
        using Stream stream = archive.GetEntry(name)!.Open();
        using MemoryStream copy = new();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}