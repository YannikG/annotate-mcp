using System.ComponentModel;

using ModelContextProtocol.Server;

namespace Annotate.Web;

[McpServerToolType]
internal sealed class ImageTools
{
    [McpServerTool(Name = "add_image"), Description("Stores an image on one plan or one document. Pass planId or documentId, not both. contentBase64 is the file and mediaType is image/png, image/jpeg, image/gif, or image/webp. The same bytes return the existing image and write nothing. Different bytes of an existing image are appended only when imageId is set and newVersion is true. Paste the returned reference into the next annotate_plan or annotate_document. Do not paste base64 or a file path into the Markdown.")]
    public static Task<string> AddImage(
        IImageHost host,
        [Description("Base64-encoded image bytes.")] string contentBase64,
        [Description("image/png, image/jpeg, image/gif, or image/webp. Omitted when the bytes identify the type.")] string? mediaType = null,
        [Description("Plan ID from annotate_plan. Omit when storing on a document.")] string? planId = null,
        [Description("Document ID from annotate_document. Omit when storing on a plan.")] string? documentId = null,
        [Description("Existing image id. Required with newVersion.")] string? imageId = null,
        [Description("True to append different bytes as the next version of imageId.")] bool newVersion = false,
        CancellationToken cancellationToken = default) =>
        host.AddAsync(contentBase64, mediaType, planId, documentId, imageId, newVersion, cancellationToken);
}