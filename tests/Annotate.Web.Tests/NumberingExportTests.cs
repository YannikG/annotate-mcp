using System.IO.Compression;
using System.Text;

using Annotate.Plans.Application;
using Annotate.Web;

namespace Annotate.Web.Tests;

public sealed class NumberingExportTests
{
    private const string Markdown =
        """
        # Study

        Caching helps [^cache]. See [@fig:flow] and [@tab:cost].

        ![Flow](https://example.com/flow.png)

        Figure: Request flow {#fig:flow}

        Table: Monthly cost {#tab:cost}
        | Store | Cost |
        | --- | --- |
        | SQLite | 0 |

        [^cache]: T. Coder, "Caching," 2020. https://example.com/caching
        [^spare]: C. Spare, "Unused," 2021.

        """;

    private const string Exported =
        """
        # Study

        Caching helps [1]. See Fig. 1 and Table I.

        ![Flow](https://example.com/flow.png)

        Fig. 1. Request flow

        TABLE I. Monthly cost
        | Store | Cost |
        | --- | --- |
        | SQLite | 0 |

        ## References

        [1] T. Coder, "Caching," 2020. https://example.com/caching

        Not cited: C. Spare, "Unused," 2021.

        """;

    [Fact]
    public void TheExportShowsTheNumbersAndEndsWithTheReferences()
    {
        RevisionFile file = RevisionExport.Build("plan", Markdown, new Dictionary<string, ImageFile>());

        Assert.Equal("plan.md", file.FileName);
        Assert.Equal(Exported, Encoding.UTF8.GetString(file.Bytes));
    }

    [Fact]
    public void DefinitionsInTheMiddleLeaveTheRestInPlace()
    {
        const string markdown = "Cited [^a].\n\n[^a]: Entry.\n\n## Later\n\nText.\n";

        RevisionFile file = RevisionExport.Build("plan", markdown, new Dictionary<string, ImageFile>());

        Assert.Equal("Cited [1].\n\n## Later\n\nText.\n\n## References\n\n[1] Entry.\n", Encoding.UTF8.GetString(file.Bytes));
    }

    [Fact]
    public void AQuotedDefinitionStaysInItsQuote()
    {
        const string markdown = "Cited [^a].\n\n> [^a]: Quoted entry.\n> More quote.\n\nAfter.\n";

        RevisionFile file = RevisionExport.Build("plan", markdown, new Dictionary<string, ImageFile>());

        Assert.Equal(Encoding.UTF8.GetBytes(markdown), file.Bytes);
    }

    [Fact]
    public void AnUnresolvedMarkerStaysAsWritten()
    {
        const string markdown = "Regex [^abc] and [@fig:none] stay.\n";

        RevisionFile file = RevisionExport.Build("plan", markdown, new Dictionary<string, ImageFile>());

        Assert.Equal(Encoding.UTF8.GetBytes(markdown), file.Bytes);
    }

    [Fact]
    public void StoredImagesAndNumbersAreRewrittenTogether()
    {
        const string image = "0b6a5c1e-3f2d-4c8e-9a71-5d2b8e4f6a10";
        string markdown = $"See [@fig:flow].\n\n![Flow](annotate-image:{image}/1)\n\nFigure: Flow {{#fig:flow}}\n";
        Dictionary<string, ImageFile> images = new(StringComparer.Ordinal)
        {
            [$"annotate-image:{image}/1"] = new ImageFile([0x89, 0x50, 0x4E, 0x47], "image/png"),
        };

        RevisionFile file = RevisionExport.Build("plan", markdown, images);

        using ZipArchive archive = new(new MemoryStream(file.Bytes), ZipArchiveMode.Read);
        using StreamReader reader = new(archive.GetEntry("plan.md")!.Open(), Encoding.UTF8);
        Assert.Equal($"See Fig. 1.\n\n![Flow](images/{image}-v1.png)\n\nFig. 1. Flow\n", reader.ReadToEnd());
    }
}