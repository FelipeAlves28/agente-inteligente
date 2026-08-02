namespace MeetingAgent.Application.Users.Dtos;

/// <summary>
/// Resultado da exclusão de usuário. <see cref="IsSelfDeletion"/> indica que o
/// próprio administrador se excluiu, exigindo logout automático (RF26).
/// </summary>
public sealed record DeleteUserResult(bool Success, string? Error, bool IsSelfDeletion)
{
    public static DeleteUserResult Ok(bool isSelfDeletion) => new(true, null, isSelfDeletion);

    public static DeleteUserResult Fail(string error, bool isSelfDeletion) => new(false, error, isSelfDeletion);
}
