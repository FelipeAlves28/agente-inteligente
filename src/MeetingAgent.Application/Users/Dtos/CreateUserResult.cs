namespace MeetingAgent.Application.Users.Dtos;

/// <summary>
/// Resultado da criação/reenvio de credenciais. A senha temporária só é exposta
/// neste momento e não é recuperável depois (RNF15).
/// </summary>
public sealed record CreateUserResult(bool Success, string? Error, string? TemporaryPassword)
{
    public static CreateUserResult Ok(string temporaryPassword) => new(true, null, temporaryPassword);

    public static CreateUserResult Fail(string error) => new(false, error, null);
}
