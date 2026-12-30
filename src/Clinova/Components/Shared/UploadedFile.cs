using Clinova.Application.Common;
using Microsoft.AspNetCore.Components.Forms;

namespace Clinova.Components.Shared;

// A file picked in the browser, read fully first because the content check needs to seek in it.
public static class UploadedFile
{
    public static async Task<MemoryStream> ReadAsync(IBrowserFile file)
    {
        if (file.Size > UploadLimits.Document) throw new ArgumentException("The file is larger than 5 MB.");
        var buffer = new MemoryStream();
        await using (var source = file.OpenReadStream(UploadLimits.Document))
            await source.CopyToAsync(buffer);
        buffer.Position = 0;
        return buffer;
    }
}
