namespace MeetingAgent.Application.AI;

/// <summary>
/// Extrai o contexto estruturado a partir da descrição do evento do Google Calendar (RF27/RF38).
/// A implementação real usa IA (lida com texto livre); havendo indisponibilidade, aplica-se o
/// fallback determinístico por rótulos (RNF07).
/// </summary>
public interface IMeetingContextExtractor
{
    Task<MeetingContextExtraction> ExtractAsync(string? description, CancellationToken cancellationToken = default);
}
