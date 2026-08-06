namespace MeetingAgent.Application.AI;

/// <summary>
/// Resultado da extração do contexto a partir da descrição do evento (RF27/RF38).
/// Todo campo é opcional: informação ausente permanece nula — a extração nunca inventa (RG-CTX.1).
/// A data/hora não é extraída do texto; usa-se a fonte autoritativa do evento (RF37).
/// </summary>
public sealed record MeetingContextExtraction(
    string? ClientName = null,
    string? CompanyName = null,
    string? RepresentativeName = null,
    string? ImplanterName = null,
    string? Objective = null,
    string? MeetingLink = null,
    string? Phone = null,
    string? Observations = null,
    string? AdditionalNotes = null)
{
    public static MeetingContextExtraction Empty { get; } = new();
}
