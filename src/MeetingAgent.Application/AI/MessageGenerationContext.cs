namespace MeetingAgent.Application.AI;

/// <summary>
/// Dados de contexto usados para gerar a mensagem de confirmação por IA (RF03).
/// </summary>
public sealed record MessageGenerationContext(
    string? ContactName,
    string? CompanyName,
    string ImplanterName,
    DateTime ScheduledAtLocal,
    string? MeetingType = null,
    string? MeetingLink = null,
    string? RepresentativeName = null,
    string? Observations = null);
