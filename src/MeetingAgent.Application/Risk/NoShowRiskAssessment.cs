using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Risk;

/// <summary>
/// Resultado da avaliação de risco de no-show, com o nível, a pontuação (0-100)
/// e os fatores que contribuíram para o resultado.
/// </summary>
public sealed record NoShowRiskAssessment(
    NoShowRiskLevel Level,
    int Score,
    IReadOnlyList<string> Reasons);
