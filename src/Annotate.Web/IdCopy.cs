using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web;

internal static class IdCopy
{
    public const string PlanCopied = "Plan ID copied";

    public const string ReviewCopied = "Review ID copied";

    public const string BlockCopied = "Block ID copied";

    public const string Failed = "Could not copy";

    public static string Plan(string id) => $"planId: {id}";

    public static string Review(string id) => $"reviewId: {id}";

    public static string Block(string reviewId, string blockKey) => $"reviewId: {reviewId}, blockId: {blockKey}";

    /// <summary>True when this host can copy, so copy commands show only where they work.</summary>
    public static bool Available(IServiceProvider services) => services.GetService<IClipboard>() is not null;

    /// <summary>Copies the text and says in a toast whether it worked.</summary>
    public static async Task CopyAsync(IServiceProvider services, string text, string success)
    {
        IClipboard? clipboard = services.GetService<IClipboard>();
        IToast? toast = services.GetService<IToast>();
        if (clipboard is null || toast is null)
        {
            return;
        }

        bool copied = await clipboard.CopyAsync(text);
        toast.Show(copied ? success : Failed);
    }
}