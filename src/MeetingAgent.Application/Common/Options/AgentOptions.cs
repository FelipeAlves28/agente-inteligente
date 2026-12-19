namespace MeetingAgent.Application.Common.Options;

/// <summary>
/// Parâmetros operacionais configuráveis do agente (RNF09).
/// </summary>
public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    /// <summary>Fuso horário da operação, usado como referência de negócio (RF40/RG-TZ.2).</summary>
    public string TimeZoneId { get; set; } = "America/Sao_Paulo";

    /// <summary>Duração padrão da reunião, em minutos, quando o evento não define término (RG-REAG.3).</summary>
    public int DefaultMeetingDurationMinutes { get; set; } = 60;

    /// <summary>Hora inicial do horário comercial (0-23).</summary>
    public int BusinessHourStart { get; set; } = 9;

    /// <summary>Hora final do horário comercial (0-23).</summary>
    public int BusinessHourEnd { get; set; } = 18;

    /// <summary>Hora das sugestões de reagendamento no período da manhã (RF07).</summary>
    public int MorningSlotHour { get; set; } = 10;

    /// <summary>Hora das sugestões de reagendamento no período da tarde (RF07).</summary>
    public int AfternoonSlotHour { get; set; } = 15;

    /// <summary>Quantidade máxima de reagendamentos automáticos consecutivos (RF09).</summary>
    public int MaxConsecutiveReschedules { get; set; } = 3;

    /// <summary>Quantidade de horários sugeridos em um reagendamento (RF07).</summary>
    public int SuggestedSlotsCount { get; set; } = 3;

    /// <summary>Tempo, em horas, para considerar o cliente sem resposta (RF11).</summary>
    public int NoResponseTimeoutHours { get; set; } = 4;

    /// <summary>Antecedência, em minutos, do lembrete pré-reunião (RF14).</summary>
    public int ReminderMinutesBefore { get; set; } = 30;

    /// <summary>Passo, em minutos, da busca de horários alternativos disponíveis (RF44).</summary>
    public int AlternativeSearchStepMinutes { get; set; } = 30;

    /// <summary>Intervalo, em segundos, entre execuções do scheduler.</summary>
    public int SchedulerPollSeconds { get; set; } = 60;
}
