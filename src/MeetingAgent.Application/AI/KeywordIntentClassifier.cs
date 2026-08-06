using System.Globalization;
using System.Text;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Classificação de intenção por palavras-chave (RNF07), usada como fallback
/// quando a IA não está configurada ou indisponível. Determinística e
/// insensível a acentos e caixa.
/// </summary>
public sealed class KeywordIntentClassifier : IIntentClassifier
{
    private const double StrongConfidence = 0.9;
    private const double QuestionConfidence = 0.75;
    private const double UnknownConfidence = 0.2;

    private static readonly string[] RescheduleKeywords =
    {
        "remarcar", "reagendar", "outro horario", "outro dia", "outra data",
        "tem outro", "podemos mudar", "mudar o horario", "trocar o horario",
        // Gírias e formas informais (RF57): "Tem como jogar pra amanhã?", "Não vai dar pra mim".
        "jogar pra", "jogar para", "empurrar pra", "empurrar para", "nao vai dar", "nao vai da"
    };

    private static readonly string[] CancelKeywords =
    {
        "cancelar", "desmarcar", "nao vou poder", "nao poderei", "nao vou participar"
    };

    private static readonly string[] DelayKeywords =
    {
        "atrasar", "atrasado", "atrasada", "mais tarde", "uns minutos"
    };

    private static readonly string[] ConfirmPhrases =
    {
        "pode confirmar", "estarei presente", "pode ser", "esta confirmado", "confirmo presenca",
        // Gírias de confirmação (RF57): "Pode pá", "Tá tranquilo".
        "pode pa", "ta tranquilo"
    };

    private static readonly string[] ConfirmWords =
    {
        "sim", "confirmo", "confirmado", "confirmar", "ok", "combinado",
        "estarei", "beleza", "perfeito", "certo", "positivo",
        // Gírias de confirmação (RF57): "Fechou!", "Demorô", "Tranquilo".
        "fechou", "demoro", "tranquilo"
    };

    private static readonly string[] QuestionWords =
    {
        "qual", "como", "onde", "quando", "quanto", "quais", "link"
    };

    private static readonly string[] GreetingPhrases =
    {
        "bom dia", "boa tarde", "boa noite", "tudo bem", "tudo bom",
        "tudo certo", "como vai", "como voce esta"
    };

    private static readonly string[] GreetingWords =
    {
        "opa", "eai", "salve", "hey", "hello", "hi"
    };

    public Task<IntentClassificationResult> ClassifyAsync(
        IntentClassificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = Classify(request.ClientMessage);
        return Task.FromResult(result);
    }

    private static IntentClassificationResult Classify(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return new IntentClassificationResult(IntentType.NotUnderstood, 0d);

        var normalized = Normalize(message);
        var words = Tokenize(normalized);

        if (ContainsAny(normalized, RescheduleKeywords))
            return new IntentClassificationResult(IntentType.Reschedule, StrongConfidence);

        if (ContainsAny(normalized, CancelKeywords))
            return new IntentClassificationResult(IntentType.Cancel, StrongConfidence);

        if (ContainsAny(normalized, DelayKeywords))
            return new IntentClassificationResult(IntentType.DelayNotice, StrongConfidence);

        if (ContainsAny(normalized, ConfirmPhrases) || ContainsAnyWord(words, ConfirmWords))
            return new IntentClassificationResult(IntentType.Confirm, StrongConfidence);

        // Uma pergunta explícita ("Oi! Qual a data?") prevalece sobre a saudação (RF30/RF32).
        if (ContainsAnyWord(words, QuestionWords))
            return new IntentClassificationResult(IntentType.Question, QuestionConfidence);

        if (IsGreeting(normalized, words))
            return new IntentClassificationResult(IntentType.Greeting, StrongConfidence);

        if (message.Contains('?'))
            return new IntentClassificationResult(IntentType.Question, QuestionConfidence);

        return new IntentClassificationResult(IntentType.NotUnderstood, UnknownConfidence);
    }

    private static bool IsGreeting(string normalizedText, HashSet<string> words)
    {
        if (ContainsAny(normalizedText, GreetingPhrases) || ContainsAnyWord(words, GreetingWords))
            return true;

        foreach (var word in words)
        {
            if (word.StartsWith("oi", StringComparison.Ordinal) || word.StartsWith("ola", StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static bool ContainsAny(string normalizedText, string[] phrases)
    {
        foreach (var phrase in phrases)
        {
            if (normalizedText.Contains(phrase, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static bool ContainsAnyWord(HashSet<string> words, string[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (words.Contains(candidate))
                return true;
        }

        return false;
    }

    private static HashSet<string> Tokenize(string normalizedText)
    {
        var tokens = normalizedText.Split(
            new[] { ' ', ',', '.', '!', '?', ';', ':', '\n', '\r', '\t' },
            StringSplitOptions.RemoveEmptyEntries);

        return new HashSet<string>(tokens, StringComparer.Ordinal);
    }

    private static string Normalize(string text)
    {
        var lowered = text.ToLowerInvariant();
        var decomposed = lowered.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
