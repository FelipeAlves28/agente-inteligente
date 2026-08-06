using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Conversations;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.AI;

/// <summary>
/// Classificação de intenção por IA (RF05) com saída estruturada. Em caso de
/// falha, recorre ao classificador por palavras-chave (RNF07).
/// </summary>
public sealed class OpenAiIntentClassifier : IIntentClassifier
{
    private const string SystemPrompt =
        "Você classifica a resposta de um cliente sobre uma reunião de implantação. " +
        "Escolha exatamente uma intenção dentre: Greeting (apenas cumprimenta, ex.: 'oi', 'bom dia'), " +
        "Confirm (confirma presença), Reschedule (quer remarcar), Cancel (quer cancelar), " +
        "Question (faz uma pergunta), DelayNotice (avisa que vai atrasar), " +
        "NotUnderstood (não foi possível entender). Se a mensagem cumprimenta e também faz uma " +
        "pergunta, classifique como Question. A mensagem pode vir de uma transcrição de áudio em " +
        "Português do Brasil, com linguagem informal, gírias e regionalismos: interprete o " +
        "significado, não apenas as palavras. Exemplos: 'Fechou', 'Demorô', 'Beleza', 'Tranquilo', " +
        "'Pode pá' → Confirm; 'Dá pra remarcar?', 'Tem como jogar pra amanhã?', 'Não vai dar pra mim' " +
        "→ Reschedule. Considere o contexto da conversa, sem classificar expressões isoladamente. " +
        "Responda com a intenção e um grau de confiança entre 0 e 1.";

    private readonly IChatClient _chatClient;
    private readonly IIntentClassifier _fallback;
    private readonly ILogger<OpenAiIntentClassifier> _logger;

    public OpenAiIntentClassifier(IChatClient chatClient, ILogger<OpenAiIntentClassifier> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
        _fallback = new KeywordIntentClassifier();
    }

    public async Task<IntentClassificationResult> ClassifyAsync(
        IntentClassificationRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, SystemPrompt),
                new(ChatRole.User, BuildUserPrompt(request))
            };

            var response = await _chatClient.GetResponseAsync<IntentResponse>(
                messages,
                cancellationToken: cancellationToken);

            if (!response.TryGetResult(out var parsed)
                || !Enum.TryParse<IntentType>(parsed.Intent, ignoreCase: true, out var intent))
            {
                return await _fallback.ClassifyAsync(request, cancellationToken);
            }

            var confidence = Math.Clamp(parsed.Confidence, 0d, 1d);
            return new IntentClassificationResult(intent, confidence);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Falha ao classificar intenção por IA. Aplicando fallback por palavras-chave (RNF07).");
            return await _fallback.ClassifyAsync(request, cancellationToken);
        }
    }

    private static string BuildUserPrompt(IntentClassificationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ConversationContext))
            return $"Resposta do cliente: {request.ClientMessage}";

        return $"Contexto: {request.ConversationContext}{Environment.NewLine}Resposta do cliente: {request.ClientMessage}";
    }

    private sealed record IntentResponse(string Intent, double Confidence);
}
