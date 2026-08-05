using MeetingAgent.Application.Calendar;

namespace MeetingAgent.Tests.Calendar.Fakes;

public sealed class FakeImplanterDirectory : IImplanterDirectory
{
    private readonly IReadOnlyList<ImplanterInfo> _implanters;

    public FakeImplanterDirectory(params ImplanterInfo[] implanters)
    {
        _implanters = implanters;
    }

    public Task<IReadOnlyList<ImplanterInfo>> GetImplantersAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(_implanters);

    public Task<ImplanterInfo?> GetImplanterAsync(string userId, CancellationToken cancellationToken = default)
        => Task.FromResult(_implanters.FirstOrDefault(implanter => implanter.UserId == userId));
}
