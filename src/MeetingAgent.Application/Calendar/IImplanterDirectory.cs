namespace MeetingAgent.Application.Calendar;

public interface IImplanterDirectory
{
    Task<IReadOnlyList<ImplanterInfo>> GetImplantersAsync(CancellationToken cancellationToken = default);

    /// <summary>Obtém o implantador (com o calendarId) por identificador de usuário. Nulo se não encontrado.</summary>
    Task<ImplanterInfo?> GetImplanterAsync(string userId, CancellationToken cancellationToken = default);
}
