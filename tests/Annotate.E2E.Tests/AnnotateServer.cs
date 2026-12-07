using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Annotate.E2E.Tests;

// The real app on Kestrel, so a browser can reach it over a loopback port.
internal sealed class AnnotateServer : WebApplicationFactory<global::Program>
{
    public AnnotateServer() => UseKestrel(0);

    public string DataDirectory { get; } = Path.Combine(Path.GetTempPath(), "annotate-e2e-" + Guid.NewGuid().ToString("N"));

    public Uri Address
    {
        get
        {
            IServerAddressesFeature? addresses = Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>();
            string address = addresses?.Addresses.FirstOrDefault()
                ?? throw new InvalidOperationException("Kestrel reported no address.");
            return new Uri(address);
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Annotate:DataDir", DataDirectory);
        builder.UseSetting("Annotate:OpenBrowser", "false");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(DataDirectory))
        {
            Directory.Delete(DataDirectory, recursive: true);
        }
    }
}