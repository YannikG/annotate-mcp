using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web.Components.Pages;
using Annotate.Web.Components.Review;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Tests;

public sealed class PlanRenderTests
{
    private const string Markdown = "# Keep me\n\nSecond paragraph stays.\n";

    [Fact]
    public async Task TypingANoteLeavesThePlanAloneUntilTheNoteIsSaved()
    {
        (BunitContext context, IRenderedComponent<ReviewPage> page, _, _, _) = Open();
        await using BunitContext owned = context;
        await page.Find("[data-review]").KeyDownAsync("c");
        int before = TextRenders(page);

        await page.Find("[data-note]").InputAsync("a");
        await page.Find("[data-note]").InputAsync("ab");
        await page.Find("[data-note]").InputAsync("abc");

        Assert.Equal(before, TextRenders(page));
        await page.Find("[data-save-note]").ClickAsync();
        page.WaitForAssertion(() => Assert.Equal("abc", page.Find("[data-plan] mark").GetAttribute("title")));
        Assert.True(TextRenders(page) > before);
    }

    [Fact]
    public void PlanTextRendersAgainOnlyWhenItsInputsChange()
    {
        using BunitContext context = new();
        Annotation note = new("n", AnnotationKind.Comment, "Keep", "why", null, 0, 2, 6, "2024-01-01 00:00:00Z");
        HashSet<string> locked = new(StringComparer.Ordinal);
        EventCallback<string> toggle = EventCallback.Factory.Create<string>(this, (string _) => { });
        IRenderedComponent<PlanText> plan = context.Render<PlanText>(parameters => parameters
            .Add(component => component.Markdown, Markdown)
            .Add(component => component.ReviewId, "review")
            .Add(component => component.BlockKeys, (IReadOnlyList<string>)["heading", "para"])
            .Add(component => component.Annotations, (IReadOnlyList<Annotation>)[])
            .Add(component => component.LockedKeys, locked)
            .Add(component => component.ToggleLock, toggle));
        int before = TextRenders(plan);

        plan.Render(parameters => parameters
            .Add(component => component.BlockKeys, (IReadOnlyList<string>)["heading", "para"])
            .Add(component => component.Annotations, (IReadOnlyList<Annotation>)[]));
        Assert.Equal(before, TextRenders(plan));

        plan.Render(parameters => parameters.Add(component => component.Annotations, (IReadOnlyList<Annotation>)[note]));
        Assert.Equal("why", plan.Find("[data-plan] mark").GetAttribute("title"));

        locked.Add("heading");
        plan.Render(parameters => parameters.Add(component => component.LockedKeys, locked));
        Assert.Equal("Unlock block", plan.Find("[data-lock-block]").GetAttribute("aria-label"));
    }

    [Fact]
    public void APrerenderedReviewIsNotLoadedAgainWhenThePageTurnsInteractive()
    {
        using MemoryCache server = new(new MemoryCacheOptions());
        (BunitContext prerender, IRenderedComponent<ReviewPage> first, FakePlans firstPlans, _, BunitPersistentComponentState written) =
            Open(server, new RendererInfo("Static", isInteractive: false));
        using BunitContext ownedPrerender = prerender;
        first.WaitForAssertion(() => Assert.NotNull(first.Find("[data-plan] h1")));
        written.TriggerOnPersisting();
        Assert.True(written.TryTake(ReviewPage.PrerenderedLoadKey, out string? token));
        Assert.Single(firstPlans.RevisionReads);

        (BunitContext interactive, IRenderedComponent<ReviewPage> page, FakePlans plans, FakeReviews reviews, _) =
            Open(server, new RendererInfo("Server", isInteractive: true), token);
        using BunitContext ownedInteractive = interactive;

        page.WaitForAssertion(() => Assert.Equal("Keep me", page.Find("[data-plan] h1").TextContent));
        Assert.Empty(plans.RevisionReads);
        Assert.Equal(0, reviews.Finds);
    }

    [Fact]
    public void AHandoverThatIsNoLongerHeldLoadsTheReview()
    {
        using MemoryCache server = new(new MemoryCacheOptions());
        (BunitContext context, IRenderedComponent<ReviewPage> page, FakePlans plans, FakeReviews reviews, _) =
            Open(server, new RendererInfo("Server", isInteractive: true), "expired");
        using BunitContext owned = context;

        page.WaitForAssertion(() => Assert.Equal("Keep me", page.Find("[data-plan] h1").TextContent));
        Assert.Single(plans.RevisionReads);
        Assert.Equal(1, reviews.Finds);
    }

    private static int TextRenders(IRenderedComponent<IComponent> component) =>
        component.FindComponents<AnnotationText>().Sum(text => text.RenderCount);

    private static (BunitContext Context, IRenderedComponent<ReviewPage> Page, FakePlans Plans, FakeReviews Reviews, BunitPersistentComponentState State) Open(
        IMemoryCache? server = null,
        RendererInfo? renderer = null,
        string? token = null)
    {
        FakePlans plans = new();
        plans.Revisions["revision"] = new(new("revision"), new PlanId("plan"), 1, Markdown, null, null, null, [], null);
        FakeReviews reviews = new()
        {
            Review = new(new("review"), new("revision"), ReviewStatus.Pending, null, [], [], [], DateTimeOffset.UnixEpoch, null),
        };
        BunitContext context = BrowseHost.Open(plans, reviews);
        context.Services.AddSingleton<ISelectionReader>(new FakeSelection { Next = new(0, 2, 6, "Keep") });
        if (server is not null)
        {
            context.Services.AddSingleton(server);
        }

        BunitPersistentComponentState state = context.Services.GetRequiredService<BunitPersistentComponentState>();
        if (renderer is not null)
        {
            context.SetRendererInfo(renderer);
        }

        if (token is not null)
        {
            state.Persist(ReviewPage.PrerenderedLoadKey, token);
        }

        IRenderedComponent<ReviewPage> page = context.Render<ReviewPage>(parameters =>
            parameters.Add(component => component.Id, "review"));
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-review]")));
        return (context, page, plans, reviews, state);
    }
}