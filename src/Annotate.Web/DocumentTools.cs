using System.ComponentModel;

using Annotate.Plans.Application;

using ModelContextProtocol.Server;

namespace Annotate.Web;

[McpServerToolType]
internal sealed class DocumentTools
{
    [McpServerTool(Name = "annotate_document"), Description("Returns immediately with a pending document review and a review URL. Send that URL to the user before await_document_review. There is no approval. The user accepts the revision, requests changes, or sets the document read-only. agent and model are required on every call.")]
    public static Task<string> AnnotateDocument(
        IDocumentHost host,
        IHttpContextAccessor http,
        McpServer server,
        [Description("The full document Markdown. Required on a first revision. Leave it out when you send edits.")] string? document = null,
        string? summary = null,
        string? previousReviewId = null,
        string? sessionId = null,
        string? cwd = null,
        [Description("Required. Agent product making this call, for example Cursor, Claude Code, or Codex CLI.")] string? agent = null,
        [Description("Required. Exact model id currently generating this document. Send it on every call.")] string? model = null,
        [Description("Optional. The document title. It names the topic and stays stable across revisions; never put a revision number in it. Send it to set or change the title. Without it, a revised document keeps its title, and a new one is named from summary or its first heading.")] string? title = null,
        [Description("Optional. A folder path in the project's document library, such as Audits/2026. Names are separated by /, match existing folders ignoring case, and missing folders are created. It files the document on its first revision only; a later revision ignores it, and a person moves the document from then on.")] string? folder = null,
        [Description("Optional. Instead of the full text on a later revision: a list of {oldText, newText} that changes the newest revision named by previousReviewId. Each oldText must occur exactly once in the text the edits before it left, and an empty newText deletes. Send edits for a small change to a long document, and the full document for a first revision or a rewrite. Never send both.")] IReadOnlyList<TextEdit>? edits = null,
        CancellationToken cancellationToken = default)
    {
        string requestHost = http.HttpContext?.Request.Host.Value ?? "";
        return host.SubmitAsync(
            new DocumentSubmission(
                document,
                summary,
                previousReviewId,
                sessionId,
                cwd,
                agent,
                model,
                server.ClientInfo?.Name,
                server.ClientInfo?.Version,
                title,
                folder,
                edits),
            requestHost,
            cancellationToken);
    }

    [McpServerTool(Name = "await_document_review"), Description("Call only after the user has the review URL. Returns accepted, changes_requested, or read_only. A pending result is normal. Call again with the same review id. Never returns approved. accepted closes the review and leaves the document editable.")]
    public static Task<string> AwaitDocumentReview(
        IDocumentHost host,
        string reviewId,
        int? waitSeconds = null,
        CancellationToken cancellationToken = default) =>
        host.WaitAsync(reviewId, waitSeconds, cancellationToken);

    [McpServerTool(Name = "archive_document"), Description(ArchiveDocumentText.Notice)]
    public static Task<string> ArchiveDocument(
        IDocumentHost host,
        [Description("Document ID from annotate_document. This does not submit a revision.")] string documentId,
        CancellationToken cancellationToken = default) =>
        host.ArchiveAsync(documentId, cancellationToken);
}