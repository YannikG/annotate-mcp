using System.Text.RegularExpressions;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace Annotate.E2E.Tests;

[Collection(SharedSite.Name)]
public sealed class ReferenceNumberingTests(AnnotateSite site)
{
    // Enough paragraphs between the citation and the References list that the list starts off-screen.
    private static readonly string Filler = string.Concat(
        Enumerable.Range(1, 30).Select(index => $"Filler paragraph {index} keeps the references below the fold.\n\n"));

    private static readonly string Plan =
        "# Caching study\n\n"
        + "Caching cuts latency [^cache], and batching helps too [^batch]. See [@fig:flow] and [@tab:cost].\n\n"
        + "```mermaid\ngraph LR\nA-->B\n```\n\n"
        + "Figure: Request flow {#fig:flow}\n\n"
        + "Table: Monthly cost {#tab:cost}\n"
        + "| Store | Cost |\n| --- | --- |\n| SQLite | 0 |\n\n"
        + Filler
        + "[^batch]: A. Writer, \"Notes,\" 2019. https://example.com/notes\n"
        + "[^cache]: T. Coder, \"Caching,\" 2020.\n";

    [Fact]
    public async Task NumbersRenderAndACitationScrollsToItsEntry()
    {
        Submitted plan = await site.Mcp.SubmitPlanAsync(Plan);
        IPage page = await site.OpenAsync(plan.ReviewPath);

        await Expect(page.Locator("[data-citation] [data-ref-link]")).ToHaveTextAsync(["[1]", "[2]"]);
        await Expect(page.Locator("[data-cross-reference] [data-ref-link]")).ToHaveTextAsync(["Fig. 1", "Table I"]);
        await Expect(page.Locator("[data-caption='figure'] [data-caption-label]")).ToHaveTextAsync("Fig. 1.");
        await Expect(page.Locator("[data-caption='table'] [data-caption-label]")).ToHaveTextAsync("TABLE I");
        await Expect(page.Locator("[data-reference-label]")).ToHaveTextAsync(["[1]", "[2]"]);
        await Expect(page.Locator("[data-contents] a").Last).ToHaveTextAsync("References");

        ILocator entry = page.Locator("#ref-1");
        await Expect(entry).ToContainTextAsync("T. Coder");
        await Expect(entry).Not.ToBeInViewportAsync();

        await page.Locator("[data-citation] [data-ref-link]").First.ClickAsync();

        await Expect(entry).ToBeInViewportAsync();
        await Expect(page).ToHaveURLAsync(new Regex(Regex.Escape(plan.ReviewPath) + "#ref-1$"));
    }
}