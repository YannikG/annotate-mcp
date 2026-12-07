using Microsoft.Playwright;

namespace Annotate.E2E.Tests;

// One server and one Chromium for the whole run. Each test gets its own browser context.
public sealed class AnnotateSite : IAsyncLifetime, IAsyncDisposable
{
    private AnnotateServer? server;

    private IPlaywright? playwright;

    private IBrowser? browser;

    private HttpClient? http;

    public Mcp Mcp { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        Assertions.SetDefaultExpectTimeout(15_000);
        server = new AnnotateServer();
        server.StartServer();
        Uri address = server.Address;
        http = new HttpClient { BaseAddress = address };
        Mcp = new Mcp(http);
        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync();
    }

    // Seeds as another agent, model, and project folder than the default Mcp.
    public Mcp McpFor(string projectFolder, string agent, string model) => new(http!, projectFolder, agent, model);

    public async Task<IPage> OpenAsync(string path, int width = 1280)
    {
        IBrowserContext context = await browser!.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = http!.BaseAddress!.ToString(),
            ViewportSize = new ViewportSize { Width = width, Height = 900 },
            ColorScheme = ColorScheme.Light,
        });
        IPage page = await context.NewPageAsync();
        await page.GotoAsync(path);

        // Pages are prerendered, and a click on prerendered markup reaches no component. FocusOnNavigate
        // moves focus to the h1 only after the circuit has rendered the page, so a focused h1 means the
        // components are live and nothing will move focus again.
        await page.WaitForFunctionAsync("() => document.activeElement?.tagName === 'H1'");
        return page;
    }

    // A page outside the app, without its content security policy.
    public async Task<IPage> OpenBlankAsync(int width)
    {
        IBrowserContext context = await browser!.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = 900 },
        });
        return await context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        IBrowser? openBrowser = browser;
        IPlaywright? driver = playwright;
        HttpClient? client = http;
        AnnotateServer? host = server;
        browser = null;
        playwright = null;
        http = null;
        server = null;
        if (openBrowser is not null)
        {
            await openBrowser.DisposeAsync();
        }

        driver?.Dispose();
        client?.Dispose();
        if (host is not null)
        {
            await host.DisposeAsync();
        }
    }

    ValueTask IAsyncDisposable.DisposeAsync() => new(DisposeAsync());
}

[CollectionDefinition(Name)]
public sealed class SharedSite : ICollectionFixture<AnnotateSite>
{
    public const string Name = "site";
}