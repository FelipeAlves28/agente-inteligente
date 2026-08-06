using MeetingAgent.Application.Calendar;
using MeetingAgent.Domain.Meetings;

namespace MeetingAgent.Tests.Calendar.Fakes;

/// <summary>
/// Disponibilidade determinística para testes: por padrão tudo está livre e sem alternativa.
/// </summary>
public sealed class FakeAvailabilityService : IAvailabilityService
{
    private readonly bool _available;
    private readonly DateTime? _alternativeLocal;

    public FakeAvailabilityService(bool available = true, DateTime? alternativeLocal = null)
    {
        _available = available;
        _alternativeLocal = alternativeLocal;
    }

    public Task<bool> IsAvailableAsync(Meeting meeting, DateTime startLocal, CancellationToken cancellationToken = default)
        => Task.FromResult(_available);

    public Task<DateTime?> FindAlternativeAsync(Meeting meeting, DateTime desiredStartLocal, CancellationToken cancellationToken = default)
        => Task.FromResult(_alternativeLocal);
}
