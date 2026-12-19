namespace MeetingAgent.Application.Conversations;

public static class ConversationReplyTemplates
{
    public static string ConfirmationAck(string? contactName)
        => string.IsNullOrWhiteSpace(contactName)
            ? "Perfeito! Reunião confirmada. Até breve."
            : $"Perfeito, {contactName}! Reunião confirmada. Até breve.";

    public static string ConfirmationFailed()
        => "Tive um problema ao registrar sua confirmação. Pode tentar novamente em instantes?";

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

    public static string RescheduleRequestedTimeAvailable(DateTime whenLocal)
        => $"{whenLocal:dd/MM} às {whenLocal:HH:mm} está disponível. Posso confirmar o reagendamento?";

    public static string RescheduleDone(DateTime whenLocal)
        => $"Pronto! Reunião reagendada para {whenLocal:dd/MM} às {whenLocal:HH:mm}.";

    public static string RescheduleAlternative(DateTime alternativeLocal)
        => $"Esse horário não está disponível. Tenho {alternativeLocal:dd/MM} às {alternativeLocal:HH:mm}. Posso reagendar para esse horário?";

    public static string RescheduleNoAvailability()
        => "Esse horário não está disponível e não encontrei outro próximo. Vou verificar com o time e retorno.";

    public static string RescheduleCalendarFailed()
        => "Não consegui concluir o reagendamento agora. Vou precisar verificar isso antes de confirmar o novo horário.";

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
        return $"{opening} Tudo bem? 😊";
    }

    public static string WeekendNoBusiness(DayOfWeek requestedDay, IReadOnlyList<DateTime> nextSlotsLocal)
    {
        var dayName = requestedDay == DayOfWeek.Saturday ? "sábados" : "domingos";

        if (nextSlotsLocal.Count == 0)
            return $"Aos {dayName} não temos expediente. Posso verificar um horário na segunda-feira para você.";

        if (nextSlotsLocal.Count == 1)
            return $"Aos {dayName} não temos expediente. Na segunda-feira tenho {nextSlotsLocal[0]:HH:mm} disponível. Posso agendar?";

        var times = string.Join(", ", nextSlotsLocal.SkipLast(1).Select(s => s.ToString("HH:mm")))
            + $" ou {nextSlotsLocal.Last():HH:mm}";
        return $"Aos {dayName} não temos expediente. Na segunda-feira tenho {times} disponíveis. Qual prefere?";
    }

    public static string OutsideBusinessHoursReply(DateTime requestedLocal)
        => $"Às {requestedLocal:HH:mm} estamos fora do horário de atendimento. Posso verificar um horário disponível até às 18h.";

    public static string AudioNotUnderstood()
        => "Não consegui entender. Pode me enviar novamente, por favor?";

    public static string AudioRescheduleTimeNotUnderstood()
        => "Entendi que você quer reagendar, mas não consegui identificar o horário. Pode me informar novamente?";

    public static string AudioNotProcessed()
        => "Não consegui processar seu áudio. Pode enviar novamente ou escrever a mensagem?";

    private static string Greeting(string? contactName)
        => string.IsNullOrWhiteSpace(contactName) ? string.Empty : $"{contactName}, ";
}
