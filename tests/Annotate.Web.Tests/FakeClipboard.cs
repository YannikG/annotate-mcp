using Annotate.Web;

namespace Annotate.Web.Tests;

internal sealed class FakeClipboard : IClipboard
{
    public string? Text { get; private set; }

    public bool Fails { get; set; }

    public Task<bool> CopyAsync(string text)
    {
        if (Fails)
        {
            return Task.FromResult(false);
        }

        Text = text;
        return Task.FromResult(true);
    }
}