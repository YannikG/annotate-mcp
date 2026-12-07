using Annotate.Plans.Application;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Tests;

public sealed class ImageRouteTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];

    [Fact]
    public async Task StoredVersionIsServedWithItsTypeAndCachedForever()
    {
        await using AnnotateApp app = new();
        IPlans plans = app.Services.GetRequiredService<IPlans>();
        IImages images = app.Services.GetRequiredService<IImages>();
        string folder = Path.Combine(Path.GetTempPath(), "annotate-" + Guid.NewGuid().ToString("N"));
        SubmitOutcome.Created plan = Assert.IsType<SubmitOutcome.Created>(await plans.SubmitAsync(
            new SubmitRevision("# Plan\n", null, folder, null, null, null, null, "Cursor", "claude-opus-4"),
            CancellationToken.None));
        ImageOutcome.Stored stored = Assert.IsType<ImageOutcome.Stored>(await images.AddAsync(
            new AddImage(Convert.ToBase64String(Png), "image/png", plan.Plan.Value, null, null, false),
            CancellationToken.None));
        using HttpClient client = app.CreateClient();

        using HttpResponseMessage response = await client.GetAsync($"/images/{stored.ImageId}/1");

        response.EnsureSuccessStatusCode();
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Png, await response.Content.ReadAsByteArrayAsync());
        Assert.NotNull(response.Headers.CacheControl);
        Assert.True(response.Headers.CacheControl!.Public);
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl.MaxAge);
        Assert.Contains(response.Headers.CacheControl.Extensions, value => value.Name == "immutable");
    }

    [Fact]
    public async Task UnknownVersionIsNotFound()
    {
        await using AnnotateApp app = new();
        using HttpClient client = app.CreateClient();

        using HttpResponseMessage response = await client.GetAsync($"/images/{Guid.NewGuid():D}/1");

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }
}