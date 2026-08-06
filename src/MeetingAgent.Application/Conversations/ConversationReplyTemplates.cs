namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Respostas padrão do agente para cada desfecho do fluxo de conversa (RF06).
/// </summary>
public static class ConversationReplyTemplates
{
    public static string ConfirmationAck(string? contactName)
        => $"{Greeting(contactName)}Perfeito, obrigado pela confirmação! Sua reunião está confirmada. Até breve.";

    public static string CancellationAck(string? contactName)
        => $"{Greeting(contactName)}Tudo bem, sua reunião foi cancelada. Se precisar reagendar, é só nos chamar.";

    public static string RescheduleProposal(IReadOnlyList<DateTime> proposedSlotsLocal)
    {
        var lines = new List<string>
        {
            "Sem problema! Consigo estes horários para reagendar:"
        };

        for (var index = 0; index < proposedSlotsLocal.Count; index++)
            lines.Add($"{index + 1}) {proposedSlotsLocal[index]:dd/MM} às {proposedSlotsLocal[index]:HH:mm}");

        lines.Add("Qual deles fica melhor para você?");
        return string.Join(Environment.NewLine, lines);
    }

    public static string RescheduleConfirmed(DateTime chosenSlotLocal)
        => $"Reagendado! Sua reunião ficou para {chosenSlotLocal:dd/MM} às {chosenSlotLocal:HH:mm}. Podemos confirmar?";

    public static string RescheduleLimitReached()
        => "Entendo que este horário não ficou bom. Vou encaminhar para um de nossos atendentes " +
           "encontrar a melhor data com você. Em breve entraremos em contato.";

    public static string DelayAck()
        => "Sem problema, obrigado por avisar! Aguardamos você.";

    public static string ClarificationRequest()
        => "Desculpe, não entendi bem. Você gostaria de confirmar, reagendar ou cancelar a reunião?";

    public static string GreetingAck(string? contactName)
    {
        var opening = string.IsNullOrWhiteSpace(contactName) ? "Oi!" : $"Oi, {contactName}!";
        return $"{opening} Tudo bem? Estou por aqui para ajudar com a nossa reunião de implantação. Como posso te ajudar?";
    }

    private static string Greeting(string? contactName)
        => string.IsNullOrWhiteSpace(contactName) ? string.Empty : $"{contactName}, ";
}
