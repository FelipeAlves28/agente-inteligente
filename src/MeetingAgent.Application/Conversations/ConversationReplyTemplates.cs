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

    public static string RescheduleProposal(IReadOnlyList<DateTime> proposedSlots)
    {
        var lines = new List<string>
        {
            "Sem problema! Consigo estes horários para reagendar:"
        };

        for (var index = 0; index < proposedSlots.Count; index++)
            lines.Add($"{index + 1}) {proposedSlots[index]:dd/MM} às {proposedSlots[index]:HH:mm}");

        lines.Add("Qual deles fica melhor para você?");
        return string.Join(Environment.NewLine, lines);
    }

    public static string RescheduleConfirmed(DateTime chosenSlotUtc)
        => $"Reagendado! Sua reunião ficou para {chosenSlotUtc:dd/MM} às {chosenSlotUtc:HH:mm}. Podemos confirmar?";

    public static string RescheduleLimitReached()
        => "Entendo que este horário não ficou bom. Vou encaminhar para um de nossos atendentes " +
           "encontrar a melhor data com você. Em breve entraremos em contato.";

    public static string DelayAck()
        => "Sem problema, obrigado por avisar! Aguardamos você.";

    public static string QuestionAck(string? meetingLink)
    {
        if (string.IsNullOrWhiteSpace(meetingLink))
            return "Ótima pergunta! Vou verificar com o implantador e retorno em instantes.";

        return $"Claro! O link da reunião é {meetingLink}. Qualquer outra dúvida, estou à disposição.";
    }

    public static string ClarificationRequest()
        => "Desculpe, não entendi bem. Você gostaria de confirmar, reagendar ou cancelar a reunião?";

    private static string Greeting(string? contactName)
        => string.IsNullOrWhiteSpace(contactName) ? string.Empty : $"{contactName}, ";
}
