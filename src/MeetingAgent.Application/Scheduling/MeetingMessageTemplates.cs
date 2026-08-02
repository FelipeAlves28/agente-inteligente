namespace MeetingAgent.Application.Scheduling;

/// <summary>
/// Mensagens padrão (template) usadas quando a geração por IA não está disponível (RNF07)
/// e para o lembrete pré-reunião (RF14).
/// </summary>
public static class MeetingMessageTemplates
{
    public static string Confirmation(string? contactName, DateTime scheduledUtc)
    {
        var greeting = string.IsNullOrWhiteSpace(contactName)
            ? "Olá! Tudo bem?"
            : $"Olá, {contactName}! Tudo bem?";

        return $"{greeting} Estamos passando para confirmar nossa reunião de implantação " +
               $"em {scheduledUtc:dd/MM} às {scheduledUtc:HH:mm}. Podemos confirmar?";
    }

    public static ReminderMessage Reminder(DateTime scheduledUtc, string? meetingLink, string? implanterName)
    {
        var hasLink = !string.IsNullOrWhiteSpace(meetingLink);

        var lines = new List<string>
        {
            "Olá! Este é um lembrete de que nossa reunião de implantação acontecerá em breve.",
            $"Data: {scheduledUtc:dd/MM/yyyy}",
            $"Horário: {scheduledUtc:HH:mm}"
        };

        if (!string.IsNullOrWhiteSpace(implanterName))
            lines.Add($"Implantador: {implanterName}");

        if (hasLink)
            lines.Add($"Link da reunião: {meetingLink}");

        lines.Add("Contamos com a sua presença!");

        return new ReminderMessage(string.Join(Environment.NewLine, lines), hasLink);
    }
}

public sealed record ReminderMessage(string Content, bool HadLink);
