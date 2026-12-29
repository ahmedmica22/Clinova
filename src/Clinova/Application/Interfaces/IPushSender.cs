namespace Clinova.Application.Interfaces;

// Delivers a lock-screen message. It must never carry clinical or personal details.
public interface IPushSender
{
    Task SendAsync(string deviceToken, string title, string message, CancellationToken cancellationToken);
}
