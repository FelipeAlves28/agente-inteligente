namespace MeetingAgent.Application.Abstractions;

/// <summary>
/// Relógio abstraído (RNF14). Expõe o instante em UTC (usado na persistência) e o
/// horário local da operação (RF40/RG-TZ), que é a referência para as regras de negócio.
/// </summary>
public interface IClock
{
    /// <summary>Instante atual em UTC (para persistência).</summary>
    DateTime UtcNow { get; }

    /// <summary>Fuso horário configurado para a operação (RG-TZ.2).</summary>
    TimeZoneInfo TimeZone { get; }

    /// <summary>Instante atual no horário local da operação — equivalente a <c>DateTime.Now</c> no fuso configurado (RF40).</summary>
    DateTime LocalNow { get; }

    /// <summary>Converte um instante em UTC para o horário local da operação (RG-TZ.1).</summary>
    DateTime ToLocal(DateTime utc);

    /// <summary>Converte um horário local da operação para UTC (RG-TZ.1).</summary>
    DateTime ToUtc(DateTime local);
}
