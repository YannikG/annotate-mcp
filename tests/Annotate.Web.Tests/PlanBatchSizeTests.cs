using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Text;

using Annotate.Web.Components.Review;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Annotate.Web.Tests;

// Blazor Server writes every string attribute of an inserted frame into the render batch, component parameters
// included. A plan's text must reach the browser about once, not once per component that renders part of it.
public sealed class PlanBatchSizeTests
{
    [Fact]
    public async Task ThePlanTextIsNotSentOncePerComponent()
    {
        string markdown = LargePlan();
        await using ServiceProvider services = new ServiceCollection()
            .AddSingleton<NavigationManager, FixedNavigation>()
            .BuildServiceProvider();
        using BatchMeter meter = new(services);

        await meter.Render(new Dictionary<string, object?> { [nameof(PlanText.Markdown)] = markdown });

        Assert.True(
            meter.AttributeCharacters < markdown.Length * 10,
            $"Batch held {meter.AttributeCharacters:N0} attribute characters for a {markdown.Length:N0}-character plan.");
    }

    private static string LargePlan()
    {
        StringBuilder plan = new();
        for (int section = 0; section < 40; section++)
        {
            plan.Append($"## Section {section}\n\n");
            plan.Append($"Paragraph {section} has **bold**, *emphasis*, and `code` in it.\n\n");
            plan.Append("- first item\n- second **item**\n- third `item`\n\n");
        }

        return plan.ToString();
    }

    private sealed class FixedNavigation : NavigationManager
    {
        public FixedNavigation() => Initialize("http://localhost/", "http://localhost/review/review");
    }

    [SuppressMessage("Usage", "BL0006", Justification = "Reads the render batch the way Blazor Server serializes it.")]
    private sealed class BatchMeter(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        public long AttributeCharacters { get; private set; }

        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

        public Task Render(IDictionary<string, object?> parameters) => Dispatcher.InvokeAsync(() =>
        {
            int id = AssignRootComponentId(InstantiateComponent(typeof(PlanText)));
            return RenderRootComponentAsync(id, ParameterView.FromDictionary(parameters));
        });

        protected override void HandleException(Exception exception) =>
            ExceptionDispatchInfo.Capture(exception).Throw();

        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
        {
            ArrayRange<RenderTreeFrame> frames = renderBatch.ReferenceFrames;
            for (int index = 0; index < frames.Count; index++)
            {
                if (frames.Array[index].FrameType == RenderTreeFrameType.Attribute
                    && frames.Array[index].AttributeValue is string text)
                {
                    AttributeCharacters += text.Length;
                }
            }

            return Task.CompletedTask;
        }
    }
}