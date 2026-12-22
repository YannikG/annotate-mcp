using System.ComponentModel;

using Annotate.Plans.Application;

using ModelContextProtocol.Server;

namespace Annotate.Web;

[McpServerToolType]
internal sealed class PlanTools
{
    [McpServerTool(Name = "annotate_plan"), Description("Returns immediately with plan_status=pending and a review URL. Send that URL to the user before await_plan_review. Do not implement the plan before plan_status=approved. If the project got archived, ask the user what to do and do not submit again until they answer. agent and model are required on every call, because either may change between revisions.")]
    public static Task<string> AnnotatePlan(
        IPlanHost host,
        IHttpContextAccessor http,
        McpServer server,
        [Description("The full plan Markdown. Required on a first revision. Leave it out when you send edits.")] string? plan = null,
        string? summary = null,
        string? previousReviewId = null,
        string? sessionId = null,
        string? cwd = null,
        string? storyUrl = null,
        string? acceptanceCriteria = null,
        [Description("Required. Agent product making this call, for example Cursor, Claude Code, or Codex CLI.")] string? agent = null,
        [Description("Required. Exact model id currently generating this plan. Send it on every call.")] string? model = null,
        [Description("Optional. Instead of the full text on a later revision: a list of {oldText, newText} that changes the newest revision named by previousReviewId. Each oldText must occur exactly once in the text the edits before it left, and an empty newText deletes. Send edits for a small change to a long plan, and the full plan for a first revision or a rewrite. Never send both.")] IReadOnlyList<TextEdit>? edits = null,
        CancellationToken cancellationToken = default)
    {
        string requestHost = http.HttpContext?.Request.Host.Value ?? "";
        return host.SubmitAsync(
            new PlanSubmission(
                plan,
                summary,
                previousReviewId,
                sessionId,
                cwd,
                storyUrl,
                acceptanceCriteria,
                agent,
                model,
                server.ClientInfo?.Name,
                server.ClientInfo?.Version,
                edits),
            requestHost,
            cancellationToken);
    }

    [McpServerTool(Name = "await_plan_review"), Description("Call only after the user has the review URL. A pending result is normal. Call again with the same review id. A stored decision is returned after a restart.")]
    public static Task<string> AwaitPlanReview(
        IPlanHost host,
        string reviewId,
        int? waitSeconds = null,
        CancellationToken cancellationToken = default) =>
        host.WaitAsync(reviewId, waitSeconds, cancellationToken);

    [McpServerTool(Name = "archive_plan"), Description(ArchivePlanText.Notice)]
    public static Task<string> ArchivePlan(
        IPlanHost host,
        [Description("Plan ID from annotate_plan. This does not submit a revision.")] string planId,
        CancellationToken cancellationToken = default) =>
        host.ArchiveAsync(planId, cancellationToken);

    [McpServerTool(Name = "get_plan_markdown_guide"), Description("Returns the Markdown the page can render. Call before a plan that uses diagrams, tables, decision fences, or stored images.")]
    public static string GetPlanMarkdownGuide(IPlanHost host) => host.Guide();

    [McpServerTool(Name = "list_revision_blocks"), Description("Lists the stored blocks of one revision. Each entry is the stable block key, the block kind, and the first line of that block.")]
    public static Task<string> ListRevisionBlocks(
        IPlanHost host,
        [Description("Revision ID.")] string revisionId,
        CancellationToken cancellationToken = default) =>
        host.ListBlocksAsync(revisionId, cancellationToken);

    [McpServerTool(Name = "read_revision_block"), Description("Returns the markdown of one stored block. Pass the revision id and the block id from list_revision_blocks.")]
    public static Task<string> ReadRevisionBlock(
        IPlanHost host,
        [Description("Revision ID.")] string revisionId,
        [Description("Block ID. The stable block key stored on that revision.")] string blockId,
        CancellationToken cancellationToken = default) =>
        host.ReadBlockAsync(revisionId, blockId, cancellationToken);

    [McpServerTool(Name = "annotate_block"), Description("Adds a comment on one whole block of a pending review. Pass the review id, the block id, and the comment. The note starts not accepted.")]
    public static Task<string> AnnotateBlock(
        IPlanHost host,
        [Description("Review ID.")] string reviewId,
        [Description("Block ID. The stable block key on that review's revision.")] string blockId,
        [Description("The comment.")] string comment,
        CancellationToken cancellationToken = default) =>
        host.AnnotateBlockAsync(reviewId, blockId, comment, cancellationToken);
}