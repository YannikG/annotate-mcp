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
        IProjectDocumentPages? documentPages = null)
    {
        BunitContext context = new();
        context.Services.AddSingleton(context.AddBunitPersistentComponentState());
        context.Services.AddSingleton(plans);
        context.Services.AddSingleton(reviews);
        context.Services.AddSingleton(pages ?? new FakeProjectPlanPages());
        context.Services.AddSingleton(documentPages ?? new FakeProjectDocumentPages());
        MemoryAutoClose preference = new();
        context.Services.AddSingleton<IAutoClosePreference>(preference);
        context.Services.AddSingleton<IReportScript>(new RecordingReport());
        return context;
    }
}