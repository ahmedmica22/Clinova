using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.Extensions.Localization;

namespace Clinova.Application.Services;

// Answers one question and keeps it in the patient's history. It never books or changes anything.
public sealed class AssistantService(IClinovaDbContextFactory factory, IAssistantModel model,
    AssistantToolbox toolbox, DoctorSearchService search, PatientAppointmentService appointments,
    IStringLocalizer<SharedText> text, TimeProvider clock)
{
    public async Task<AssistantReply> AskAsync(ClaimsPrincipal actor, AskInput input, CancellationToken ct)
    {
        var question = input.Text?.Trim();
        if (string.IsNullOrEmpty(question) || question.Length > 500)
            throw new ArgumentException("Write a question of up to 500 characters.");
        var kind = AssistantPolicy.Classify(question);
        // Identifiers are neither sent anywhere nor stored.
        if (kind == QuestionKind.Sensitive) question = text["[Removed: personal details]"];
        var (answer, doctors) = await AnswerAsync(actor, kind, question, ct);
        return await SaveAsync(actor, input.ConversationId, question, answer, doctors, ct);
    }

    private async Task<(string, IReadOnlyList<DoctorResult>)> AnswerAsync(ClaimsPrincipal actor, QuestionKind kind,
        string question, CancellationToken ct)
    {
        switch (kind)
        {
            case QuestionKind.Sensitive:
                return (text["Please do not share phone, ID, card numbers or email addresses here."], []);
            case QuestionKind.Medical:
                return (text["I cannot give medical advice. Book a doctor to discuss it. In an emergency call 123."], []);
            case QuestionKind.Personal:
                return (await UpcomingAsync(actor, ct), []);
            default:
                var specialties = await search.GetSpecialtiesAsync(ct);
                var choice = await model.ChooseAsync(question, specialties.Select(s => s.Name).ToList(), ct);
                return choice is null
                    ? (text["The assistant is unavailable right now. Please try again later."], [])
                    : await toolbox.RunAsync(choice, ct);
        }
    }

    // Personal information is read here and never given to the model.
    private async Task<string> UpcomingAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(ClinicTime.LocalDateTime(clock.GetUtcNow()));
        var next = (await appointments.ListAsync(actor, ct))
            .Where(a => a.Date >= today && a.Status is AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn)
            .OrderBy(a => a.Date).ThenBy(a => a.Start).FirstOrDefault();
        return next is null
            ? text["You have no upcoming appointments."]
            : text["Your next appointment is with {0} on {1} at {2}. Open My appointments to change it.",
                next.Doctor, next.Date.ToString("yyyy-MM-dd"), next.Start.ToString("HH:mm")];
    }

    private async Task<AssistantReply> SaveAsync(ClaimsPrincipal actor, int? conversationId, string question,
        string answer, IReadOnlyList<DoctorResult> doctors, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var now = clock.GetUtcNow();
        Conversation conversation;
        if (conversationId is int id) conversation = await db.RequireOwnConversationAsync(actor, id, ct);
        else
        {
            var patientId = await db.RequirePatientIdAsync(actor, ct);
            conversation = new Conversation(patientId, question.Length > 60 ? question[..60] : question, now, now);
            db.Conversations.Add(conversation);
            await db.SaveChangesAsync(ct);
        }
        conversation.Touch(now);
        var asked = new ChatMessage(conversation.Id, SenderType.Patient, question, now);
        var replied = new ChatMessage(conversation.Id, SenderType.Assistant, answer, now);
        db.ChatMessages.Add(asked);
        await db.SaveChangesAsync(ct);
        db.ChatMessages.Add(replied);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(conversation.Id, View(asked), View(replied), doctors);
    }

    private static ChatMessageView View(ChatMessage message) =>
        new(message.Id, message.SenderType, message.Content, message.CreatedAt);
}
