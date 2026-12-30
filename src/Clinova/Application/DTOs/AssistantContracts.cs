using System.ComponentModel.DataAnnotations;
using Clinova.Domain.Enums;

namespace Clinova.Application.DTOs;

// ConversationId is null for the first message of a new conversation.
public sealed record AskInput(int? ConversationId, [Required, MaxLength(500)] string Text);
public sealed record ConversationView(int Id, string Title, DateTimeOffset UpdatedAt);
public sealed record ChatMessageView(int Id, SenderType Sender, string Content, DateTimeOffset CreatedAt);
public sealed record AssistantReply(int ConversationId, ChatMessageView Question, ChatMessageView Answer,
    IReadOnlyList<DoctorResult> Doctors);
