using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Notifications;
using MeetingAgent.Domain.Notifications;
using MeetingAgent.Domain.Repositories;
using Microsoft.Extensions.Options;

namespace MeetingAgent.Application.Scheduling;

/// <summary>
/// Varre as reuniões aguardando resposta e, ultrapassado o prazo sem interação
/// do cliente (RF11), marca-as como <c>NoResponse</c> e notifica o implantador
/// para acompanhamento humano.
/// </summary>
public sealed class NoResponseDispatchService : INoResponseDispatchService
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly INotificationService _notificationService;
    private readonly IClock _clock;
    private readonly AgentOptions _options;

    public NoResponseDispatchService(
        IMeetingRepository meetingRepository,
        INotificationService notificationService,
        IClock clock,
        IOptions<AgentOptions> options)
    {
        _meetingRepository = meetingRepository;
        _notificationService = notificationService;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<int> DispatchNoResponsesAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var threshold = now.AddHours(-_options.NoResponseTimeoutHours);

        var meetings = await _meetingRepository.ListAwaitingResponseAsync(now, threshold, cancellationToken);

        foreach (var meeting in meetings)
        {
            meeting.MarkNoResponse();

            await _notificationService.NotifyImplanterAsync(
                meeting.Id,
                meeting.ImplanterUserId,
                NotificationReason.ClientNoResponse,
                "O cliente não respondeu à confirmação dentro do prazo.",
                cancellationToken);
        }

        if (meetings.Count > 0)
            await _meetingRepository.SaveChangesAsync(cancellationToken);

        return meetings.Count;
    }
}
