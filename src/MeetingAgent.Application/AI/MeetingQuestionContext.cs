namespace MeetingAgent.Application.AI;

/// <summary>
/// Contexto da reunião (RF27/RF38) usado para responder perguntas do cliente na conversa
/// (RF28/RF29). Campos nulos representam informação ausente — nunca devem ser inventados (RF39).
/// </summary>
public sealed record MeetingQuestionContext(
    string Question,
    string? ClientName,
    string? CompanyName,
    string? RepresentativeName,
    string ImplanterName,
    DateTime ScheduledAtLocal,
    DateTime? EndLocal,
    string? Objective,
    string? MeetingLink,
    string? Observations);
