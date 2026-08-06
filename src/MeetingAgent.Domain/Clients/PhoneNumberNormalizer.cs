namespace MeetingAgent.Domain.Clients;

/// <summary>
/// Normaliza telefones brasileiros para o formato aceito pelo WhatsApp (RF02): apenas
/// dígitos, com o DDI 55. Números com DDD e sem DDI recebem o prefixo; números que já
/// possuem o DDI são preservados. Entradas ambíguas mantêm os dígitos sem inventar código.
/// </summary>
public static class PhoneNumberNormalizer
{
    private const string BrazilCountryCode = "55";
    private const int LocalNumberMinLength = 10;
    private const int LocalNumberMaxLength = 11;

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.Length == 0)
            return null;

        if (digits.Length is LocalNumberMinLength or LocalNumberMaxLength)
            return BrazilCountryCode + digits;

        return digits;
    }
}
