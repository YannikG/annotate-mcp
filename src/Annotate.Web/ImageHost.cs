using Annotate.Plans.Application;

namespace Annotate.Web;

internal sealed class ImageHost(IImages images) : IImageHost
{
    public async Task<string> AddAsync(
        string? contentBase64,
        string? mediaType,
        string? planId,
        string? documentId,
        string? imageId,
        bool newVersion,
        CancellationToken cancellationToken)
    {
        ImageOutcome outcome = await images.AddAsync(
            new AddImage(contentBase64, mediaType, planId, documentId, imageId, newVersion),
            cancellationToken);
        return outcome switch
        {
            ImageOutcome.Stored stored => Stored(stored),
            ImageOutcome.Refused refused => Error(refused.Error),
            ImageOutcome.ProjectArchived archived => ArchivedProject(archived.DisplayName),
            ImageOutcome.PlanArchived plan => ArchivedPlan(plan.Title),
            ImageOutcome.DocumentArchived document => ArchivedDocument(document.Title),
            ImageOutcome.ReadOnlyDocument readOnly => ReadOnly(readOnly.Title),
            _ => throw new InvalidOperationException("Image upload was not recognised."),
        };
    }

    private static string Stored(ImageOutcome.Stored stored) =>
        $"""
        image_id: {stored.ImageId}
        version: {stored.Version}
        reference: {stored.Reference}
        created: {(stored.Created ? "true" : "false")}
        """;

    private static string ArchivedPlan(string title) =>
        $"""
        This plan is archived.
        Plan: {title}

        Archive is not a new variant. Ask the user whether to restore this plan or start a new one. Do not submit again until they answer.
        """;

    private static string ArchivedDocument(string title) =>
        $"""
        This document is archived.
        Document: {title}

        Archive is not a new revision. Ask the user whether to restore this document or start a new one. Do not submit again until they answer.
        """;

    private static string ArchivedProject(string displayName) =>
        $"""
        This project got archived.
        Project: {displayName}

        Ask the user what to do. Do not submit again until they answer.
        """;

    private static string ReadOnly(string title) =>
        $"""
        This document is read-only.
        Document: {title}

        Ask the user to lift read-only before submitting another revision.
        """;

    private static string Error(string message) =>
        message.StartsWith("Error: ", StringComparison.Ordinal) ? message : "Error: " + message;
}