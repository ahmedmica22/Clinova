using Clinova.Application.Interfaces;

namespace Clinova.Infrastructure.Storage;

public sealed class VerificationDocumentStore : IVerificationDocumentStore
{
    private readonly string _directory;

    public VerificationDocumentStore(IWebHostEnvironment environment, IConfiguration configuration)
    {
        _directory = Path.GetFullPath(configuration["VerificationStorage:Directory"]
            ?? Path.Combine(environment.ContentRootPath, "App_Data", "verification"));
        var webRoot = Path.GetFullPath(environment.WebRootPath).TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        if ((_directory + Path.DirectorySeparatorChar).StartsWith(webRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Verification storage must be outside the web root.");
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);
        var reference = Guid.NewGuid().ToString("N") + extension;
        await using var output = new FileStream(Resolve(reference), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(output, cancellationToken);
        return reference;
    }

    public Task<Stream> OpenAsync(string reference, CancellationToken cancellationToken) =>
        Task.FromResult<Stream>(new FileStream(Resolve(reference), FileMode.Open, FileAccess.Read, FileShare.Read));

    public Task DeleteAsync(string reference)
    {
        File.Delete(Resolve(reference));
        return Task.CompletedTask;
    }

    private string Resolve(string reference)
    {
        if (Path.GetFileName(reference) != reference || reference.Contains('\\') || reference.Contains('/'))
            throw new ArgumentException("Invalid document reference.");
        return Path.Combine(_directory, reference);
    }
}
