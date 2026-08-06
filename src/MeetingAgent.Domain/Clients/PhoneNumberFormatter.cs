namespace MeetingAgent.Domain.Clients;

/// <summary>
/// Formata telefones brasileiros para exibição no padrão "+55 (DD) NNNNN-NNNN" (RF-CLI.4).
/// Reaproveita a normalização de <see cref="PhoneNumberNormalizer"/> e, quando o número não
/// corresponde a um padrão brasileiro reconhecido, devolve o valor original sem alterar.
/// </summary>
public static class PhoneNumberFormatter
{
    private const string BrazilCountryCode = "55";
    private const int LocalNumberStartIndex = 4;
    private const int SubscriberSuffixLength = 4;

    public static string? FormatBrazilian(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = PhoneNumberNormalizer.Normalize(value);
        if (normalized is null)
            return null;

        var isBrazilianNumber = normalized.Length is 12 or 13 && normalized.StartsWith(BrazilCountryCode);
        if (!isBrazilianNumber)
            return value;

        var areaCode = normalized.Substring(2, 2);
        var subscriber = normalized[LocalNumberStartIndex..];
        var prefix = subscriber[..^SubscriberSuffixLength];
        var suffix = subscriber[^SubscriberSuffixLength..];

        return $"+{BrazilCountryCode} ({areaCode}) {prefix}-{suffix}";
    }
}
