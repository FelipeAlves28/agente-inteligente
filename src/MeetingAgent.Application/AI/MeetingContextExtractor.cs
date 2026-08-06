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
        string? phone = null;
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
                case ContextField.Phone:
                    phone ??= value;
                    break;
                case ContextField.Observations:
                    observations ??= value;
                    break;
            }
        }

        company ??= RecoverCompany(lines);

        var extraction = new MeetingContextExtraction(
            ClientName: clientName,
            CompanyName: company,
            RepresentativeName: representative,
            ImplanterName: implanter,
            Objective: objective,
            MeetingLink: link,
            Phone: phone,
            Observations: observations);

        return Task.FromResult(extraction);
    }

    private static readonly IReadOnlySet<string> CompanyLegalSuffixes =
        new HashSet<string>(StringComparer.Ordinal) { "ltda", "eireli", "epp", "mei" };

    // Rótulos que indicam empresa mesmo sem dois-pontos (aplicados a qualquer linha).
    private static readonly IReadOnlyList<string> CompanyLabelPrefixes =
        new[] { "empresa", "razao social", "nome juridico" };

    // Rótulos removidos do início de uma linha já reconhecida como empresa pelo sufixo jurídico.
    private static readonly IReadOnlyList<string> CompanyStripPrefixes =
        new[] { "empresa", "cliente", "razao social", "nome juridico" };

    /// <summary>
    /// Recupera o nome da empresa quando não há o rótulo com dois-pontos: aceita
    /// "Empresa/Razão Social/Nome Jurídico &lt;valor&gt;" seguido de espaço e, como fallback, uma
    /// linha terminada em sufixo jurídico (LTDA, EIRELI, EPP, MEI). Conservador: não infere
    /// empresa de texto livre comum.
    /// </summary>
    private static string? RecoverCompany(IReadOnlyList<string> lines)
    {
        foreach (var rawLine in lines)
        {
            var company = StripLeadingLabel(rawLine.Trim(), CompanyLabelPrefixes);
            if (company is not null)
                return company;
        }

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (EndsWithCompanyLegalSuffix(line))
                return StripLeadingLabel(line, CompanyStripPrefixes) ?? line;
        }

        return null;
    }

    private static bool EndsWithCompanyLegalSuffix(string line)
    {
        var tokens = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 2)
            return false;

        var lastToken = tokens[^1].Trim('.', ',', ';', ')', '-');
        return CompanyLegalSuffixes.Contains(NormalizeLabel(lastToken));
    }

    private static string? StripLeadingLabel(string line, IReadOnlyList<string> prefixes)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var prefix in prefixes)
        {
            var prefixWordCount = prefix.Count(character => character == ' ') + 1;
            if (words.Length <= prefixWordCount)
                continue;

            var leading = string.Join(' ', words.Take(prefixWordCount).Select(NormalizeLabel));
            if (leading == prefix)
                return string.Join(' ', words.Skip(prefixWordCount)).Trim();
        }

        return null;
    }

    private static Dictionary<string, ContextField> BuildLabelMap() => new(StringComparer.Ordinal)
    {
        ["cliente"] = ContextField.Company,
        ["empresa"] = ContextField.Company,
        ["razao social"] = ContextField.Company,
        ["nome juridico"] = ContextField.Company,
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
        ["telefone"] = ContextField.Phone,
        ["fone"] = ContextField.Phone,
        ["tel"] = ContextField.Phone,
        ["celular"] = ContextField.Phone,
        ["cel"] = ContextField.Phone,
        ["whatsapp"] = ContextField.Phone,
        ["zap"] = ContextField.Phone,
        ["wpp"] = ContextField.Phone,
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
        Phone,
        Observations
    }
}
