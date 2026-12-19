using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Risk;

public interface INoShowRiskAssessor
{
    NoShowRiskAssessment Assess(Meeting meeting);
}
