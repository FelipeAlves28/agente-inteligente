namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Data e/ou horário que o cliente informou explicitamente ao pedir reagendamento
/// (RF41). Valores em horário local da operação (RF40). Campos nulos indicam que a
/// informação não foi identificada na mensagem.
/// </summary>
public sealed record RescheduleRequest(DateOnly? Date, TimeOnly? Time)
{
    public static readonly RescheduleRequest None = new(null, null);

    /// <summary>Verdadeiro quando há data e horário suficientes para validar um horário específico (Fluxo B).</summary>
    public bool HasExplicitDateTime => Date is not null && Time is not null;

    /// <summary>Combina data e horário local em um <see cref="DateTime"/> não especificado (a converter para UTC).</summary>
    public DateTime? ToLocalDateTime()
        => HasExplicitDateTime
            ? Date!.Value.ToDateTime(Time!.Value, DateTimeKind.Unspecified)
            : null;
}
