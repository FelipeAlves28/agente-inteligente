using MeetingAgent.Application.Abstractions;
using MeetingAgent.Domain.Auditing;
using MeetingAgent.Infrastructure.Persistence;

namespace MeetingAgent.Infrastructure.Auditing;

public sealed class AuditService : IAuditService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public AuditService(AppDbContext dbContext, ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task RecordAsync(string action, string? details = null, CancellationToken cancellationToken = default)
    {
        var log = new AuditLog(
            action,
            DateTime.UtcNow,
            _currentUser.UserId,
            _currentUser.UserName,
            details);

        _dbContext.AuditLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
