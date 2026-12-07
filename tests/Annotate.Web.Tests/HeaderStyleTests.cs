using System.Text.RegularExpressions;

namespace Annotate.Web.Tests;

public sealed class HeaderStyleTests
{
    [Fact]
    public void StateBadgesFlowInlineAfterTheTitleText()
    {
        string layout = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Annotate.Web", "wwwroot", "css", "layout.css"));

        Assert.Matches(@"\.page-header-title\s*\{[^}]*display:\s*block", layout);
        Assert.Matches(@"\.page-header-title\s+h1\s*\{[^}]*display:\s*inline;", layout);
        Assert.Matches(@"\.page-header-title\s+\.badge\s*\{[^}]*vertical-align:\s*middle", layout);
    }

    private static string RepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Annotate.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Could not locate Annotate.slnx.");
    }
}