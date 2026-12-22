using Annotate.Markdown;

namespace Annotate.Markdown.Tests;

public sealed class FenceClosingTests
{
    [Theory]
    [InlineData("```\ncode\n```\n", true)]
    [InlineData("~~~~sh\nls\n~~~~", true)]
    [InlineData("```\ncode\n", false)]
    [InlineData("````\ncode\n```\n", false)]
    public void FenceRecordsWhetherItsClosingLineIsThere(string source, bool closed)
    {
        ParseOutcome.Ok ok = Assert.IsType<ParseOutcome.Ok>(PlanMarkdown.Parse(source));

        Assert.Equal(closed, Assert.IsType<CodeBlock>(Assert.Single(ok.Document.Blocks)).Closed);
    }

    [Fact]
    public void FenceThatRunsToTheEndOfItsQuoteIsOpen()
    {
        ParseOutcome.Ok ok = Assert.IsType<ParseOutcome.Ok>(PlanMarkdown.Parse("> ```\n> code\n\nAfter\n"));

        QuoteBlock quote = Assert.IsType<QuoteBlock>(ok.Document.Blocks[0]);
        Assert.False(Assert.IsType<CodeBlock>(Assert.Single(quote.Children)).Closed);
    }
}