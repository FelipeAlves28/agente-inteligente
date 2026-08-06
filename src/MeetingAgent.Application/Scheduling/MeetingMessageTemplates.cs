namespace MeetingAgent.Application.Scheduling;

/// <summary>
/// Mensagens padrão (template) usadas quando a geração por IA não está disponível (RNF07)
/// e para o lembrete pré-reunião (RF14).
/// </summary>
public static class MeetingMessageTemplates
{
    public static string Confirmation(string? contactName, DateTime scheduledLocal)
    {
        var greeting = string.IsNullOrWhiteSpace(contactName)
            ? "Olá! Tudo bem?"
            : $"Olá, {contactName}! Tudo bem?";

        return $"{greeting} Estamos passando para confirmar nossa reunião de implantação " +
               $"em {scheduledLocal:dd/MM} às {scheduledLocal:HH:mm}. Podemos confirmar?";
    }

    public static ReminderMessage Reminder(DateTime scheduledLocal, string? meetingLink, string? implanterName)
    {
        var hasLink = !string.IsNullOrWhiteSpace(meetingLink);

        var lines = new List<string>
        {
            "Olá! Este é um lembrete de que nossa reunião de implantação acontecerá em breve.",
            $"Data: {scheduledLocal:dd/MM/yyyy}",
            $"Horário: {scheduledLocal:HH:mm}"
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
