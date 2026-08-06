using MeetingAgent.Domain.Conversations;
using MeetingAgent.Domain.Meetings;
using MeetingAgent.Domain.Notifications;

namespace MeetingAgent.Web.Infrastructure;

public static class DisplayLabels
{
    public static string ForStatus(MeetingStatus status) => status switch
    {
        MeetingStatus.Scheduled => "Agendada",
        MeetingStatus.ConfirmationSent => "Confirmação enviada",
        MeetingStatus.Confirmed => "Confirmada",
        MeetingStatus.RescheduleRequested => "Reagendamento solicitado",
        MeetingStatus.Rescheduled => "Reagendada",
        MeetingStatus.AwaitingHuman => "Aguardando implantador",
        MeetingStatus.NoResponse => "Sem resposta",
        MeetingStatus.Cancelled => "Cancelada",
        _ => status.ToString()
    };

    public static string StatusCss(MeetingStatus status) => status switch
    {
        MeetingStatus.Confirmed => "bg-success",
        MeetingStatus.Cancelled => "bg-danger",
        MeetingStatus.NoResponse or MeetingStatus.AwaitingHuman => "bg-warning text-dark",
        MeetingStatus.Rescheduled or MeetingStatus.RescheduleRequested => "bg-info text-dark",
        _ => "bg-secondary"
    };

    public static string ForChannel(MessageChannel channel) => channel switch
    {
        MessageChannel.WhatsApp => "WhatsApp",
        MessageChannel.Email => "E-mail",
        _ => channel.ToString()
    };

    public static string ForDirection(MessageDirection direction) => direction switch
    {
        MessageDirection.Outbound => "Enviada",
        MessageDirection.Inbound => "Recebida",
        _ => direction.ToString()
    };

    public static string ForReason(NotificationReason reason) => reason switch
    {
        NotificationReason.EscalatedToHuman => "Escalado para atendimento",
        NotificationReason.ClientCancelled => "Cliente cancelou",
        NotificationReason.ClientNoResponse => "Cliente sem resposta",
        _ => reason.ToString()
    };

    public static string ForRisk(NoShowRiskLevel level) => level switch
    {
        NoShowRiskLevel.Low => "Baixo",
        NoShowRiskLevel.Medium => "Médio",
        NoShowRiskLevel.High => "Alto",
        _ => level.ToString()
    };

    public static string RiskCss(NoShowRiskLevel level) => level switch
    {
        NoShowRiskLevel.High => "bg-danger",
        NoShowRiskLevel.Medium => "bg-warning text-dark",
        _ => "bg-success"
    };

    public static string ForIntent(IntentType intent) => intent switch
    {
        IntentType.Greeting => "Cumprimento",
        IntentType.Confirm => "Confirmar",
        IntentType.Reschedule => "Reagendar",
        IntentType.Cancel => "Cancelar",
        IntentType.Question => "Dúvida",
        IntentType.DelayNotice => "Aviso de atraso",
        IntentType.NotUnderstood => "Não compreendido",
        _ => intent.ToString()
    };

    public static string ForMessageKind(MessageKind kind) => kind switch
    {
        MessageKind.ClientReply => "Resposta do cliente",
        MessageKind.AgentReply => "Resposta do agente",
        MessageKind.AutomaticConfirmation => "Confirmação automática",
        MessageKind.ManualConfirmation => "Confirmação manual",
        MessageKind.Reminder => "Lembrete",
        MessageKind.Reschedule => "Reagendamento",
        MessageKind.ClientAudio => "Áudio do cliente",
        _ => kind.ToString()
    };
}
