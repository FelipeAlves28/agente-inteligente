namespace MeetingAgent.Application.Scheduling;

/// <summary>
/// Resultado de um envio manual disparado pelo administrador (RF34/RF35).
/// </summary>
public sealed record ManualDispatchResult(bool IsSuccess, string Detail)
{
    public static ManualDispatchResult Success(string detail) => new(true, detail);

    public static ManualDispatchResult Failure(string detail) => new(false, detail);
}
