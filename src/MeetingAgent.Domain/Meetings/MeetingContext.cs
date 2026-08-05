namespace MeetingAgent.Domain.Meetings;

/// <summary>
/// Contexto estruturado extraído da descrição do evento do Google Calendar (RF27/RF38).
/// Campos ausentes permanecem nulos — a extração nunca inventa dados (RG-CTX.1).
/// O objetivo da reunião não é guardado aqui: ele reutiliza <see cref="Meeting.Title"/> /
/// <see cref="Meeting.MeetingType"/>.
/// </summary>
public sealed class MeetingContext
{
    public string? RepresentativeName { get; private set; }
    public string? Observations { get; private set; }
    public string? AdditionalNotes { get; private set; }
    public DateTime? EndUtc { get; private set; }

    private MeetingContext()
    {
    }

    public MeetingContext(
        string? representativeName,
        string? observations,
        string? additionalNotes,
        DateTime? endUtc)
    {
        RepresentativeName = Normalize(representativeName);
        Observations = Normalize(observations);
        AdditionalNotes = Normalize(additionalNotes);
        EndUtc = endUtc;
    }

    public bool IsEmpty =>
        RepresentativeName is null &&
        Observations is null &&
        AdditionalNotes is null &&
        EndUtc is null;

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
