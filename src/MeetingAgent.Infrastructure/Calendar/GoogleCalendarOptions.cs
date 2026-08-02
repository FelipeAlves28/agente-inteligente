namespace MeetingAgent.Infrastructure.Calendar;

public sealed class GoogleCalendarOptions
{
    public const string SectionName = "GoogleCalendar";

    /// <summary>Caminho do arquivo JSON da service account.</summary>
    public string? ServiceAccountJsonPath { get; set; }

    /// <summary>Nome da aplicação enviado à API do Google.</summary>
    public string ApplicationName { get; set; } = "MeetingAgent";

    /// <summary>
    /// Quando verdadeiro, usa delegação em todo o domínio para impersonar
    /// cada implantador e ler a agenda pessoal dele.
    /// </summary>
    public bool ImpersonateUsers { get; set; } = true;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ServiceAccountJsonPath);
}
