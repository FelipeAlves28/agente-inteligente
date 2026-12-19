namespace MeetingAgent.Application.AI;

public interface IIntentClassifier
{
    Task<IntentClassificationResult> ClassifyAsync(IntentClassificationRequest request, CancellationToken cancellationToken = default);
}
