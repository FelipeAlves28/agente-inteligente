namespace MeetingAgent.Application.AI;

public interface IMeetingQuestionResponder
{
    Task<string> AnswerAsync(MeetingQuestionContext context, CancellationToken cancellationToken = default);
}
