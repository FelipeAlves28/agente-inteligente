namespace MeetingAgent.Application.AI;

/// <summary>
/// Responde perguntas do cliente sobre a reunião com base no contexto real (RF28/RF29).
/// A implementação real usa IA fundamentada no contexto; havendo indisponibilidade, aplica-se
/// o fallback determinístico por palavras-chave (RNF07). Nunca inventa informação (RF39).
/// </summary>
public interface IMeetingQuestionResponder
{
    Task<string> AnswerAsync(MeetingQuestionContext context, CancellationToken cancellationToken = default);
}
