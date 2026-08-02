using MeetingAgent.Application.Abstractions;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Risk;

/// <summary>
/// Heurística de risco de no-show baseada no estado da reunião: situação atual,
/// reagendamentos acumulados, ausência de telefone e proximidade sem confirmação.
/// </summary>
public sealed class NoShowRiskService : INoShowRiskAssessor
{
    private const int MediumThreshold = 25;
    private const int HighThreshold = 50;
    private const int MaxRescheduleScore = 30;
    private const int RescheduleWeight = 15;
    private const int ProximityWindowHours = 24;

    private readonly IClock _clock;

    public NoShowRiskService(IClock clock)
    {
        _clock = clock;
    }

    public NoShowRiskAssessment Assess(Meeting meeting)
    {
        if (meeting.Status == MeetingStatus.Confirmed)
            return new NoShowRiskAssessment(NoShowRiskLevel.Low, 0, new[] { "Reunião confirmada pelo cliente." });

        if (meeting.Status == MeetingStatus.Cancelled)
            return new NoShowRiskAssessment(NoShowRiskLevel.Low, 0, new[] { "Reunião cancelada." });

        var reasons = new List<string>();
        var score = ScoreStatus(meeting.Status, reasons);

        score += ScoreReschedules(meeting.ConsecutiveRescheduleCount, reasons);
        score += ScoreMissingPhone(meeting, reasons);
        score += ScoreProximity(meeting, reasons);

        score = Math.Clamp(score, 0, 100);

        return new NoShowRiskAssessment(ResolveLevel(score), score, reasons);
    }

    private static int ScoreStatus(MeetingStatus status, List<string> reasons)
    {
        switch (status)
        {
            case MeetingStatus.NoResponse:
                reasons.Add("Cliente não respondeu ao contato.");
                return 50;
            case MeetingStatus.AwaitingHuman:
                reasons.Add("Caso escalado para atendimento humano.");
                return 40;
            case MeetingStatus.RescheduleRequested:
                reasons.Add("Reagendamento em aberto aguardando o cliente.");
                return 30;
            case MeetingStatus.ConfirmationSent:
                reasons.Add("Confirmação enviada, sem resposta do cliente.");
                return 25;
            case MeetingStatus.Rescheduled:
                reasons.Add("Reunião foi reagendada.");
                return 20;
            default:
                reasons.Add("Reunião ainda não confirmada.");
                return 15;
        }
    }

    private static int ScoreReschedules(int rescheduleCount, List<string> reasons)
    {
        if (rescheduleCount <= 0)
            return 0;

        reasons.Add($"{rescheduleCount} reagendamento(s) acumulado(s).");
        return Math.Min(rescheduleCount * RescheduleWeight, MaxRescheduleScore);
    }

    private static int ScoreMissingPhone(Meeting meeting, List<string> reasons)
    {
        if (meeting.Client.HasPhone)
            return 0;

        reasons.Add("Cliente sem telefone; contato apenas por e-mail.");
        return 10;
    }

    private int ScoreProximity(Meeting meeting, List<string> reasons)
    {
        var hoursUntilMeeting = (meeting.ScheduledAtUtc - _clock.UtcNow).TotalHours;

        if (hoursUntilMeeting < 0 || hoursUntilMeeting > ProximityWindowHours)
            return 0;

        reasons.Add("Menos de 24h para a reunião sem confirmação.");
        return 15;
    }

    private static NoShowRiskLevel ResolveLevel(int score)
    {
        if (score >= HighThreshold)
            return NoShowRiskLevel.High;

        if (score >= MediumThreshold)
            return NoShowRiskLevel.Medium;

        return NoShowRiskLevel.Low;
    }
}
