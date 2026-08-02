namespace MeetingAgent.Web.Infrastructure;

/// <summary>
/// Modelo do partial <c>_Icon</c> que renderiza um ícone SVG inline do Heroicons.
/// </summary>
/// <param name="Name">Nome do ícone (Heroicons outline), ex.: "calendar-days".</param>
/// <param name="CssClass">Classes CSS adicionais aplicadas ao SVG, ex.: "hi-sm".</param>
public sealed record IconModel(string Name, string? CssClass = null);
