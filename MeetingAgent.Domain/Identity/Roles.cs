namespace MeetingAgent.Domain.Identity;

public static class Roles
{
    public const string Administrator = "Administrador";
    public const string Implanter = "Implantador";

    public static readonly IReadOnlyList<string> All = new[] { Administrator, Implanter };
}
