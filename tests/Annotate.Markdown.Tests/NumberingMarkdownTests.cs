using Annotate.Markdown;

namespace Annotate.Markdown.Tests;

public sealed class NumberingMarkdownTests
{
    private const string Numbered =
        """
        # Study

        Caching helps [^cache] and so does batching [^batch]. See [@fig:flow] and [@tab:cost]. Caching again [^cache].

        ```mermaid
        graph LR; A-->B
        ```

        Figure: Request flow {#fig:flow}

        ![Second](https://example.com/b.png)

        Figure: Without a key

        Table: Monthly cost {#tab:cost}
        | Store | Cost |
        | --- | --- |
        | SQLite | 0 |

        [^batch]: A. Writer, "Notes," 2019. https://example.com/notes.
        [^cache]: T. Coder, "Caching," 2020.

        """;

    [Fact]
    public void CitationsAreNumberedByFirstCitation()
    {
        Numbering numbers = Parse(Numbered).Numbers;

        Assert.Equal(1, numbers.Citation("cache"));
        Assert.Equal(2, numbers.Citation("batch"));
        Assert.Equal(["cache", "batch"], numbers.References.Select(entry => entry.Key));
        Assert.Equal([1, 2], numbers.References.Select(entry => entry.Number));
        Assert.Null(numbers.Error);
        Assert.Empty(numbers.Unused);
    }

    [Fact]
    public void CitationAndCrossReferenceAreInlinesOverTheirSource()
    {
        ParagraphBlock paragraph = Assert.IsType<ParagraphBlock>(Parse(Numbered).Blocks[1]);

        CitationInline citation = paragraph.Inlines.OfType<CitationInline>().First();
        Assert.Equal("cache", citation.Key);
        Assert.Equal("[^cache]", Numbered[citation.Start..citation.End]);
        CrossReferenceInline[] crosses = [.. paragraph.Inlines.OfType<CrossReferenceInline>()];
        Assert.Equal([CaptionKind.Figure, CaptionKind.Table], crosses.Select(cross => cross.Kind));
        Assert.Equal(["flow", "cost"], crosses.Select(cross => cross.Key));
        Assert.Equal("[@tab:cost]", Numbered[crosses[1].Start..crosses[1].End]);
    }

    [Fact]
    public void CaptionsAreNumberedAndLabelledIeeeStyle()
    {
        PlanDocument document = Parse(Numbered);
        Numbering numbers = document.Numbers;

        Caption[] captions = [.. numbers.Captions];
        Assert.Equal(3, captions.Length);
        Assert.Equal((CaptionKind.Figure, 1, "flow"), (captions[0].Kind, captions[0].Number, captions[0].Key));
        Assert.Equal("Request flow", Numbered[captions[0].TitleStart..captions[0].TitleEnd]);
        Assert.Equal("Figure: Request flow {#fig:flow}", Numbered[captions[0].Start..captions[0].End]);
        Assert.Equal(document.Blocks[2].Start, captions[0].TargetStart);
        Assert.Equal((CaptionKind.Figure, 2, (string?)null), (captions[1].Kind, captions[1].Number, captions[1].Key));
        Assert.Equal((CaptionKind.Table, 1, "cost"), (captions[2].Kind, captions[2].Number, captions[2].Key));
        Assert.Equal("Fig. 1.", Numbering.Label(captions[0]));
        Assert.Equal("TABLE I", Numbering.Label(captions[2]));
        Assert.Same(captions[2], numbers.CaptionAt(captions[2].Start));
        Assert.Same(captions[0], numbers.FigureAt(document.Blocks[2].Start));
    }

    [Fact]
    public void CrossReferencesReadFigAndTableRoman()
    {
        PlanDocument document = Parse(Numbered);
        CrossReferenceInline[] crosses = [.. Assert.IsType<ParagraphBlock>(document.Blocks[1]).Inlines.OfType<CrossReferenceInline>()];

        Assert.Equal("Fig. 1", document.Numbers.Label(crosses[0]));
        Assert.Equal("Table I", document.Numbers.Label(crosses[1]));
    }

    [Theory]
    [InlineData(1, "I")]
    [InlineData(4, "IV")]
    [InlineData(9, "IX")]
    [InlineData(14, "XIV")]
    [InlineData(40, "XL")]
    [InlineData(1994, "MCMXCIV")]
    public void TablesUseRomanNumerals(int number, string roman) =>
        Assert.Equal(roman, Numbering.Roman(number));

    [Fact]
    public void DefinitionsParagraphHoldsOneEntryPerMarkerLine()
    {
        PlanDocument document = Parse(Numbered);
        ParagraphBlock definitions = Assert.IsType<ParagraphBlock>(document.Blocks[^1]);

        Assert.True(document.Numbers.Defines(definitions.Start));
        ReferenceEntry batch = document.Numbers.References.Single(entry => entry.Key == "batch");
        Assert.Equal("[^batch]: ", Numbered[batch.Start..batch.TextStart]);
        Assert.Equal("A. Writer, \"Notes,\" 2019. https://example.com/notes.", Numbered[batch.TextStart..batch.End]);
        LinkInline url = Assert.Single(batch.Inlines.OfType<LinkInline>());
        Assert.Equal("https://example.com/notes", url.Destination);
        Assert.Equal("https://example.com/notes", Numbered[url.Start..url.End]);
    }

    [Fact]
    public void AnEntryContinuesOnTheFollowingLines()
    {
        const string source = "Cited [^a].\n\n[^a]: First line\n  second line\n";

        ReferenceEntry entry = Assert.Single(Parse(source).Numbers.References);

        Assert.Equal("First line\n  second line", source[entry.TextStart..entry.End]);
    }

    [Fact]
    public void TheNewSyntaxKeepsBlockSpansAndOrdinals()
    {
        PlanDocument document = Parse(Numbered);

        Assert.Equal(
            [BlockKind.Heading, BlockKind.Paragraph, BlockKind.Code, BlockKind.Paragraph, BlockKind.Paragraph,
                BlockKind.Paragraph, BlockKind.Paragraph, BlockKind.Table, BlockKind.Paragraph],
            document.Blocks.Select(block => block.Kind));
        Assert.Equal(Numbered.IndexOf("Figure: Request", StringComparison.Ordinal), document.Blocks[3].Start);
        Assert.Equal(Numbered.IndexOf("[^batch]:", StringComparison.Ordinal), document.Blocks[8].Start);
        Assert.Equal(Numbered.Length, document.Blocks[8].End);
    }

    [Fact]
    public void ADefinitionLineInsideAParagraphDoesNotSplitIt()
    {
        const string source = "Text first\n[^a]: not a definition\n";

        PlanDocument document = Parse(source);

        Assert.Single(document.Blocks);
        Assert.False(document.Numbers.Defines(0));
        Assert.Empty(document.Numbers.References);
    }

    [Theory]
    [InlineData("![a](https://example.com/a.png)\n\nText between.\n\nFigure: Late\n")]
    [InlineData("Plain text.\n\nFigure: No figure\n")]
    [InlineData("Figure: Before the image\n\n![a](https://example.com/a.png)\n")]
    [InlineData("Table: After the table\n\nText.\n\n| a |\n| --- |\n| 1 |\n")]
    [InlineData("| a |\n| --- |\n| 1 |\n\nTable: Below the table\n")]
    [InlineData("![a](https://example.com/a.png) and words\n\nFigure: Not only an image\n")]
    public void CaptionsAttachOnlyWhenAdjacent(string source) =>
        Assert.Empty(Parse(source).Numbers.Captions);

    [Fact]
    public void CaptionsInsideContainersAttachToTheirSibling()
    {
        const string source = "> ![a](https://example.com/a.png)\n>\n> Figure: Quoted {#fig:q}\n\nSee [@fig:q].\n";

        PlanDocument document = Parse(source);

        Assert.Equal(1, Assert.Single(document.Numbers.Captions).Number);
        Assert.Null(document.Numbers.Error);
    }

    [Fact]
    public void AForwardCrossReferenceResolves()
    {
        const string source = "See [@fig:a].\n\n![a](https://example.com/a.png)\n\nFigure: Later {#fig:a}\n";

        Assert.Null(Parse(source).Numbers.Error);
    }

    [Theory]
    [InlineData("Cited [^missing] and [^a].\n\n[^a]: One.\n", "Reference [^missing] has no definition.")]
    [InlineData("See [@fig:none].\n\nTable: Cost {#tab:cost}\n| A |\n| --- |\n| 1 |\n", "Cross-reference [@fig:none] has no figure.")]
    [InlineData("See [@tab:none].\n\n![a](https://example.com/a.png)\n\nFigure: Flow {#fig:flow}\n", "Cross-reference [@tab:none] has no table.")]
    [InlineData("Cited [^a].\n\n[^a]: One.\n[^a]: Two.\n", "Reference [^a] is defined more than once.")]
    public void ProblemsNameTheKey(string source, string error) =>
        Assert.StartsWith(error, Parse(source).Numbers.Error);

    [Theory]
    [InlineData("A regex like [^a-z] in prose.\n")]
    [InlineData("Character classes `[^a-z]` and [^0-9] stay text.\n\n```\nmatch [^a-z]+\n```\n")]
    [InlineData("A link label [@fig:x] without any figure or table.\n")]
    public void TextWithoutDefinitionsOrCaptionsIsNeverAProblem(string source) =>
        Assert.Null(Parse(source).Numbers.Error);

    [Fact]
    public void ADuplicateCaptionKeyIsAProblem()
    {
        const string source = "![a](https://example.com/a.png)\n\nFigure: One {#fig:x}\n\n![b](https://example.com/b.png)\n\nFigure: Two {#fig:x}\n";

        Assert.StartsWith("Label {#fig:x} is used more than once.", Parse(source).Numbers.Error);
    }

    [Fact]
    public void ALabelUsedThreeTimesIsOneProblem()
    {
        const string source = "![a](https://example.com/a.png)\n\nFigure: One {#fig:x}\n\n![b](https://example.com/b.png)\n\nFigure: Two {#fig:x}\n\n![c](https://example.com/c.png)\n\nFigure: Three {#fig:x}\n";

        string error = Parse(source).Numbers.Error!;

        Assert.Single(error.Split("Label {#fig:x} is used more than once.", StringSplitOptions.None).Skip(1));
    }

    [Theory]
    [InlineData("Cited [^a].\n\n> [^a]: Quoted entry.\n")]
    [InlineData("Cited [^a].\n\n<details>\n<summary>More</summary>\n\n[^a]: Folded entry.\n\n</details>\n")]
    public void ADefinitionInsideAContainerIsPlainText(string source)
    {
        PlanDocument document = Parse(source);

        Assert.Empty(document.Numbers.References);
        Assert.Null(document.Numbers.Error);
        Block container = document.Blocks[^1];
        Block child = container switch
        {
            QuoteBlock quote => Assert.Single(quote.Children),
            DetailsBlock details => Assert.Single(details.Children),
            _ => throw new InvalidOperationException(container.Kind.ToString()),
        };
        Assert.False(document.Numbers.Defines(child.Start));
    }

    [Fact]
    public void ADefinitionNeverCitedIsUnusedNotAProblem()
    {
        const string source = "Cited [^a].\n\n[^a]: One.\n[^b]: Two.\n";

        Numbering numbers = Parse(source).Numbers;

        Assert.Null(numbers.Error);
        Assert.Equal(["b"], numbers.Unused);
        Assert.Equal([1, null], numbers.References.Select(entry => entry.Number));
    }

    [Fact]
    public void ALinkWithACaretLabelStaysALink()
    {
        ParagraphBlock paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(Parse("[^a](https://example.com)\n").Blocks));

        Assert.IsType<LinkInline>(Assert.Single(paragraph.Inlines));
    }

    [Theory]
    [InlineData("# Plain\n\nNo numbering here, [only brackets] and Figure: words.\n")]
    [InlineData("Regex [^abc] in prose stays text when nothing defines it.\n")]
    public void ADocumentWithoutDefinitionsOrCaptionsHasNoNumbers(string source)
    {
        Numbering numbers = Parse(source).Numbers;

        Assert.True(numbers.IsEmpty);
        Assert.Empty(numbers.Unused);
    }

    [Fact]
    public void GuideShowsTheNumberingSyntax()
    {
        string guide = PlanMarkdown.Guide;

        Assert.Contains("[^key]:", guide, StringComparison.Ordinal);
        Assert.Contains("Figure: <caption> {#fig:key}", guide, StringComparison.Ordinal);
        Assert.Contains("Table: <title> {#tab:key}", guide, StringComparison.Ordinal);
        Assert.Contains("[@fig:key]", guide, StringComparison.Ordinal);
        Assert.Contains("[@tab:key]", guide, StringComparison.Ordinal);
        Assert.Contains("refuses the submit", guide, StringComparison.Ordinal);
    }

    private static PlanDocument Parse(string source) =>
        Assert.IsType<ParseOutcome.Ok>(PlanMarkdown.Parse(source)).Document;
}