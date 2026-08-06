using System.Text.RegularExpressions;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Remove marcadores de preenchimento (ex.: "[Seu Nome]", "[Nome da Empresa]") que a IA
/// pode inserir quando não há informação para a assinatura (RF03/RG-CTX.1), garantindo que
/// nenhum placeholder chegue ao cliente. Preserva links markdown e URLs entre colchetes.
/// </summary>
public static partial class MessageSanitizer
{
    public static string RemovePlaceholders(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return string.Empty;

        var withoutPlaceholders = PlaceholderPattern().Replace(content, " ");
        var withoutSpaceBeforePunctuation = SpaceBeforePunctuationPattern().Replace(withoutPlaceholders, "$1");
        var collapsedSpaces = RepeatedSpacePattern().Replace(withoutSpaceBeforePunctuation, " ");

        var lines = collapsedSpaces
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);

        var joined = string.Join('\n', lines).Trim();
        return DanglingSignOffPattern().Replace(joined, string.Empty).Trim();
    }

    // Colchetes ou chaves usados como placeholder. Ignora links markdown ("[texto](url)")
    // e URLs entre colchetes ("[https://...]") para não descartar informação legítima.
    [GeneratedRegex(@"(\[(?![^\]\n]*://)[^\]\n]*\](?!\())|(\{[^}\n]*\})")]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex(@"\s+([,.;:!?])")]
    private static partial Regex SpaceBeforePunctuationPattern();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex RepeatedSpacePattern();

    [GeneratedRegex(@"[,;:]\s*$")]
    private static partial Regex DanglingSignOffPattern();
}
