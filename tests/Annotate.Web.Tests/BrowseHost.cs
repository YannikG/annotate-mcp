using Annotate.Plans.Application;
using Annotate.Reviews.Application;
using Annotate.Web;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.Extensions.DependencyInjection;

namespace Annotate.Web.Tests;

internal static class BrowseHost
{
    public static BunitContext Open(
        IPlans plans,
        IReviews reviews,
        IProjectPlanPages? pages = null,
        IProjectDocumentPages? documentPages = null,
        IFolders? folders = null,
        IDocuments? documents = null)
    {
        BunitContext context = new();
        context.Services.AddSingleton(context.AddBunitPersistentComponentState());
        context.Services.AddSingleton(plans);
        context.Services.AddSingleton(reviews);
        context.Services.AddSingleton(pages ?? new FakeProjectPlanPages());
        context.Services.AddSingleton(documentPages ?? new FakeProjectDocumentPages());
        context.Services.AddSingleton(folders ?? new FakeFolders());
        context.Services.AddSingleton(documents ?? new FakeDocuments());
        context.Services.AddSingleton<IToast>(new ToastHub(TimeSpan.FromHours(1)));
        MemoryAutoClose preference = new();
        context.Services.AddSingleton<IAutoClosePreference>(preference);
        context.Services.AddSingleton<IReportScript>(new RecordingReport());
        return context;
    }
}