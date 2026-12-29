namespace Clinova.Application.Interfaces;

public interface IProtectedFileStore
{
    Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken);
    Task<Stream> OpenAsync(string reference, CancellationToken cancellationToken);
    Task DeleteAsync(string reference);
}
