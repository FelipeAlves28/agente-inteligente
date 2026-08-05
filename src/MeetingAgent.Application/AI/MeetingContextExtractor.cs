using System.Globalization;
using System.Text;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Extração de contexto por rótulos (RNF07), usada como fallback quando a IA não está
/// configurada ou indisponível. Determinística e insensível a acentos e caixa.
///
/// Interpreta descrições estruturadas no formato "Rótulo: valor" (uma por linha). Para
/// descrições em texto livre, é conservadora e retorna os campos vazios, jamais inventando
/// informação (RG-CTX.1) — a extração rica de texto livre (RF38) é responsabilidade da IA.
/// </summary>
public sealed class MeetingContextExtractor : IMeetingContextExtractor
{
    private static readonly IReadOnlyDictionary<string, ContextField> LabelMap = BuildLabelMap();

    public Task<MeetingContextExtraction> ExtractAsync(string? description, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(description))
            return Task.FromResult(MeetingContextExtraction.Empty);

        string? company = null;
        string? clientName = null;
        string? representative = null;
        string? implanter = null;
        string? objective = null;
        string? link = null;
        string? observations = null;

        var lines = description.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawLine in lines)
        {
            var separatorIndex = rawLine.IndexOf(':');
            if (separatorIndex <= 0)
                continue;

            var label = NormalizeLabel(rawLine[..separatorIndex]);
            var value = rawLine[(separatorIndex + 1)..].Trim();
            if (value.Length == 0 || !LabelMap.TryGetValue(label, out var field))
                continue;

            switch (field)
            {
                case ContextField.Company:
                    company ??= value;
                    break;
                case ContextField.ClientName:
                    clientName ??= value;
                    break;
                case ContextField.Representative:
                    representative ??= value;
                    break;
                case ContextField.Implanter:
                    implanter ??= value;
                    break;
                case ContextField.Objective:
                    objective ??= value;
                    break;
                case ContextField.Link:
                    link ??= value;
                    break;
                case ContextField.Observations:
                    observations ??= value;
                    break;
            }
        }

        var extraction = new MeetingContextExtraction(
            ClientName: clientName,
            CompanyName: company,
            RepresentativeName: representative,
            ImplanterName: implanter,
            Objective: objective,
            MeetingLink: link,
            Observations: observations);

        return Task.FromResult(extraction);
    }

    private static Dictionary<string, ContextField> BuildLabelMap() => new(StringComparer.Ordinal)
    {
        ["cliente"] = ContextField.Company,
        ["empresa"] = ContextField.Company,
        ["responsavel"] = ContextField.Representative,
        ["representante"] = ContextField.Representative,
        ["contato"] = ContextField.Representative,
        ["implantador"] = ContextField.Implanter,
        ["consultor"] = ContextField.Implanter,
        ["objetivo"] = ContextField.Objective,
        ["assunto"] = ContextField.Objective,
        ["tema"] = ContextField.Objective,
        ["motivo"] = ContextField.Objective,
        ["link"] = ContextField.Link,
        ["url"] = ContextField.Link,
        ["observacao"] = ContextField.Observations,
        ["observacoes"] = ContextField.Observations,
        ["obs"] = ContextField.Observations
    };

    private static string NormalizeLabel(string label)
    {
        var lowered = label.Trim().ToLowerInvariant();
        var decomposed = lowered.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private enum ContextField
    {
        Company,
        ClientName,
        Representative,
        Implanter,
        Objective,
        Link,
        Observations
    }
}
