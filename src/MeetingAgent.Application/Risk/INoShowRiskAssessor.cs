using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Application.Risk;

/// <summary>
/// Estima o risco de não comparecimento de uma reunião a partir de sinais do
/// seu estado atual (heurística).
/// </summary>
public interface INoShowRiskAssessor
{
    NoShowRiskAssessment Assess(Meeting meeting);
}
