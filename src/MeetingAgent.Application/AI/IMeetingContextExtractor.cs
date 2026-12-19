namespace MeetingAgent.Application.AI;

public interface IMeetingContextExtractor
{
    Task<MeetingContextExtraction> ExtractAsync(string? description, CancellationToken cancellationToken = default);
}
