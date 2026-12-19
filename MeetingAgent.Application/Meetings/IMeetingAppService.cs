using MeetingAgent.Application.Meetings.Dtos;

namespace MeetingAgent.Application.Meetings;

public interface IMeetingAppService
{
    Task<IReadOnlyList<MeetingListItemDto>> GetMeetingsAsync(
        string userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default);

    Task<MeetingDetailDto> GetMeetingDetailAsync(
        int meetingId,
        string userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default);
}
