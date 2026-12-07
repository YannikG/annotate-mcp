namespace Annotate.Plans.Domain;

internal sealed class ImageVersion
{
    public string ImageId { get; private set; }

    public int Number { get; private set; }

    public string ContentHash { get; private set; }

    public string MediaType { get; private set; }

    public int ByteLength { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public ImageVersion(
        string imageId,
        int number,
        string contentHash,
        string mediaType,
        int byteLength,
        DateTimeOffset createdAt)
    {
        ImageId = imageId;
        Number = number;
        ContentHash = contentHash;
        MediaType = mediaType;
        ByteLength = byteLength;
        CreatedAt = createdAt;
    }

    private ImageVersion()
    {
        ImageId = "";
        ContentHash = "";
        MediaType = "";
    }
}