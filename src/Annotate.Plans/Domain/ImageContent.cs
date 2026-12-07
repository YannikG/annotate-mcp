using System.Security.Cryptography;

namespace Annotate.Plans.Domain;

internal static class ImageContent
{
    public const int MaxBytes = 8 * 1024 * 1024;

    public static DecodeOutcome Decode(string? base64, string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(base64))
        {
            return new DecodeOutcome.Bad("Image content was rejected.");
        }

        string compact = base64.Trim();
        if (compact.Length > ((MaxBytes + 2) / 3) * 4)
        {
            return new DecodeOutcome.Bad("Image is too large.");
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(compact);
        }
        catch (FormatException)
        {
            return new DecodeOutcome.Bad("Image content was rejected.");
        }

        if (bytes.Length == 0)
        {
            return new DecodeOutcome.Bad("Image content was rejected.");
        }

        if (bytes.Length > MaxBytes)
        {
            return new DecodeOutcome.Bad("Image is too large.");
        }

        string? sniffed = Sniff(bytes);
        if (sniffed is null)
        {
            return new DecodeOutcome.Bad("Image content was rejected.");
        }

        if (!string.IsNullOrWhiteSpace(mediaType)
            && !sniffed.Equals(mediaType.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return new DecodeOutcome.Bad("Image type was rejected.");
        }

        string hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        return new DecodeOutcome.Ok(bytes, sniffed, hash);
    }

    private static string? Sniff(byte[] bytes)
    {
        if (bytes.Length >= 8
            && bytes[0] == 0x89
            && bytes[1] == 0x50
            && bytes[2] == 0x4E
            && bytes[3] == 0x47
            && bytes[4] == 0x0D
            && bytes[5] == 0x0A
            && bytes[6] == 0x1A
            && bytes[7] == 0x0A)
        {
            return "image/png";
        }

        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (bytes.Length >= 6
            && bytes[0] == (byte)'G'
            && bytes[1] == (byte)'I'
            && bytes[2] == (byte)'F'
            && bytes[3] == (byte)'8'
            && (bytes[4] == (byte)'7' || bytes[4] == (byte)'9')
            && bytes[5] == (byte)'a')
        {
            return "image/gif";
        }

        if (bytes.Length >= 12
            && bytes[0] == (byte)'R'
            && bytes[1] == (byte)'I'
            && bytes[2] == (byte)'F'
            && bytes[3] == (byte)'F'
            && bytes[8] == (byte)'W'
            && bytes[9] == (byte)'E'
            && bytes[10] == (byte)'B'
            && bytes[11] == (byte)'P')
        {
            return "image/webp";
        }

        return null;
    }
}

internal abstract record DecodeOutcome
{
    private DecodeOutcome()
    {
    }

    internal sealed record Ok(byte[] Bytes, string MediaType, string Hash) : DecodeOutcome;

    internal sealed record Bad(string Error) : DecodeOutcome;
}