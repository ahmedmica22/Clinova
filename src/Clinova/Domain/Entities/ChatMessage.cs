using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class ChatMessage
{
    private ChatMessage() { }

    public ChatMessage(
        int conversationId,
        SenderType senderType,
        string content,
        DateTimeOffset createdAt)
    {
        ConversationId = conversationId;
        SenderType = senderType;
        Content = content;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public int ConversationId { get; private set; }
    public SenderType SenderType { get; private set; }
    public string Content { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
}
