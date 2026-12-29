namespace Clinova.Application.Common;

// Uploaded files are identified by their content, never by the client's name or type.
internal static class ImageAndDocumentFiles
{
    public static async Task<MemoryStream> ReadLimitedAsync(Stream content, int limit, CancellationToken ct)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > limit) throw new ArgumentException($"File exceeds {limit / (1024 * 1024)} MB.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }
        buffer.Position = 0;
        return buffer;
    }

    // Returns null when the content is neither PNG nor JPEG.
    public static string? ImageExtension(MemoryStream file)
    {
        var bytes = file.GetBuffer().AsSpan(0, (int)file.Length);
        if (bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a })) return ".png";
        return bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ? ".jpg" : null;
    }

    public static bool IsPdf(MemoryStream file) => file.GetBuffer().AsSpan(0, (int)file.Length).StartsWith("%PDF-"u8);

    public static string ContentType(string reference) => Path.GetExtension(reference) switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" => "image/jpeg",
        _ => "application/octet-stream"
    };
}
