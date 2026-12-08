using Annotate.Plans;
using Annotate.Plans.Application;
using Annotate.Reviews;
using Annotate.Web;
using Annotate.Web.Components;

using ModelContextProtocol.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 16 * 1024 * 1024;
});

string databasePath = AnnotateDatabase.Path(builder.Configuration);
string connectionString = "Data Source=" + databasePath;
string dataDirectory = Path.GetDirectoryName(databasePath)
    ?? throw new InvalidOperationException("Annotate data directory was not set.");
string[] trustedStoryDomains = builder.Configuration.GetSection("Annotate:TrustedStoryDomains").Get<string[]>() ?? [];

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHealthChecks();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<PlanTools>()
    .WithTools<DocumentTools>()
    .WithTools<ImageTools>();
builder.Services.AddPlans(new PlansSettings(connectionString, trustedStoryDomains, dataDirectory));
builder.Services.AddReviews(new ReviewsSettings(connectionString));
builder.Services.AddSingleton<IProjectPlanPages>(new SqliteProjectPlanPages(connectionString));
builder.Services.AddSingleton<IProjectDocumentPages>(new SqliteProjectDocumentPages(connectionString));
builder.Services.AddSingleton<IGlobalSearch>(new SqliteGlobalSearch(connectionString));
builder.Services.AddSingleton<IBrowserProcess, ShellBrowserProcess>();
builder.Services.AddSingleton<IReviewBrowser>(provider => new ReviewBrowser(
    ReviewBrowser.CurrentPlatform(),
    provider.GetRequiredService<IBrowserProcess>()));
builder.Services.AddSingleton<IPlanHost, PlanHost>();
builder.Services.AddSingleton<IDocumentHost, DocumentHost>();
builder.Services.AddSingleton<IImageHost, ImageHost>();
builder.Services.AddScoped<ISelectionReader, JsSelectionReader>();
builder.Services.AddScoped<IReportScript, JsReportScript>();
builder.Services.AddScoped<IClipboard, JsClipboard>();
builder.Services.AddScoped<ToastHub>();
builder.Services.AddScoped<IToast>(provider => provider.GetRequiredService<ToastHub>());
builder.Services.AddSingleton<IAutoClosePreference>(new FileAutoClosePreference(dataDirectory));
builder.Services.AddMemoryCache();
builder.Services.AddHostedService<DatabaseStartup>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["Content-Security-Policy"] = "default-src 'self'";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers.Remove("Server");
        return Task.CompletedTask;
    });

    if (!LoopbackHost.Accepts(context.Request.Host.Value))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    await next(context);
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapHealthChecks("/health");
app.MapGet("/images/{imageId}/{version:int}", async (
    string imageId,
    int version,
    IImages images,
    HttpResponse response,
    CancellationToken cancellationToken) =>
{
    ImageFile? file = await images.ReadAsync(imageId, version, cancellationToken);
    if (file is null)
    {
        return Results.NotFound();
    }

    // A version's bytes never change, so the browser may keep them forever.
    response.Headers.CacheControl = "public, max-age=31536000, immutable";
    return Results.File(file.Bytes, file.MediaType);
});
app.MapMcp("/mcp");
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;