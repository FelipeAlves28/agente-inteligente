namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Data e/ou horário que o cliente informou explicitamente ao pedir reagendamento
/// (RF41). Valores em horário local da operação (RF40). Campos nulos indicam que a
/// informação não foi identificada na mensagem.
/// </summary>
public sealed record RescheduleRequest(DateOnly? Date, TimeOnly? Time)
{
    public static readonly RescheduleRequest None = new(null, null);

    /// <summary>Verdadeiro quando há data e horário informados juntos.</summary>
    public bool HasExplicitDateTime => Date is not null && Time is not null;

    /// <summary>
    /// Verdadeiro quando o cliente informou um horário (com ou sem data). O horário é o dado
    /// mínimo para disparar o Fluxo B (RF41/RF45): a data assume a da própria reunião quando
    /// omitida (ex.: "pode mudar para 11:30?").
    /// </summary>
    public bool HasTime => Time is not null;

    /// <summary>
    /// Resolve o horário local usando a data informada ou, na ausência, a <paramref name="fallbackDate"/>
    /// (data atual da reunião). Retorna nulo quando o cliente não informou horário.
    /// </summary>
    public DateTime? ResolveLocalDateTime(DateOnly fallbackDate)
        => Time is null
            ? null
            : (Date ?? fallbackDate).ToDateTime(Time.Value, DateTimeKind.Unspecified);
}
