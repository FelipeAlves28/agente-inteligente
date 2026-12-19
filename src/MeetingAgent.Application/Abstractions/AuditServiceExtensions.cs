using MeetingAgent.Domain.Auditing;

namespace MeetingAgent.Application.Abstractions;

public static class AuditServiceExtensions
{
    private const int MaxAuditedPathLength = 200;

    /// <summary>
    /// Audita um acesso negado (RNF16) com o caminho do recurso pedido. Só caminhos locais são
    /// aceitos e a query string é descartada porque pode carregar identificadores ou tokens.
    /// </summary>
    public static Task RecordAccessDeniedAsync(
        this IAuditService auditService, string? returnUrl, CancellationToken cancellationToken = default)
        => auditService.RecordAsync(AuditActions.AccessDenied, DescribeResource(returnUrl), cancellationToken);

    private static string? DescribeResource(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl) || returnUrl[0] != '/' || returnUrl.StartsWith("//") || returnUrl.StartsWith("/\\"))
            return null;

        var path = returnUrl.Split('?', '#')[0];
        return $"Recurso: {(path.Length > MaxAuditedPathLength ? path[..MaxAuditedPathLength] : path)}";
    }
}
