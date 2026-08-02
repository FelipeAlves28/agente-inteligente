namespace MeetingAgent.Application.Scheduling;

/// <summary>
/// Marca como "sem resposta" as reuniões cuja confirmação foi enviada e não
/// tiveram interação do cliente dentro do prazo (RF11).
/// </summary>
public interface INoResponseDispatchService
{
    Task<int> DispatchNoResponsesAsync(CancellationToken cancellationToken = default);
}
