namespace MeetingAgent.Domain.Clients;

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
