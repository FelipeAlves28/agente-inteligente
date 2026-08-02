namespace MeetingAgent.Application.Users.Dtos;

/// <summary>
/// Resultado simples de uma operação administrativa (sucesso ou erro com mensagem).
/// </summary>
public sealed record OperationResult(bool Success, string? Error)
{
    public static OperationResult Ok() => new(true, null);

    public static OperationResult Fail(string error) => new(false, error);
}
