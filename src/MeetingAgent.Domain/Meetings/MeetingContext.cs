namespace MeetingAgent.Domain.Meetings;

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
