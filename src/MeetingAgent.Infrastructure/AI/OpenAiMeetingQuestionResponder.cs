using MeetingAgent.Application.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.AI;

/// <summary>
/// Responde perguntas do cliente por IA (RF28), fundamentada exclusivamente no contexto real da
/// reunião (RF29). Nunca inventa informação: quando o dado não existe, reconhece a ausência de
/// forma natural (RF39). Em caso de falha ou resposta vazia, aplica o fallback determinístico (RNF07).
/// </summary>
public sealed class OpenAiMeetingQuestionResponder : IMeetingQuestionResponder
{
    private const string SystemPrompt =
        "Você é um assistente cordial que responde perguntas de clientes sobre uma reunião de " +
        "implantação. Responda APENAS com base nos dados fornecidos no contexto, em português do " +
        "Brasil, de forma curta, direta e natural. Responda apenas o que foi perguntado, sem " +
        "repetições, saudações longas nem texto de preenchimento. Nunca invente informações: se o " +
        "dado solicitado não estiver no contexto, diga de maneira natural que não encontrou essa " +
        "informação nos dados da reunião. Não use emojis.";

    private readonly IChatClient _chatClient;
    private readonly IMeetingQuestionResponder _fallback;
    private readonly ILogger<OpenAiMeetingQuestionResponder> _logger;

    public OpenAiMeetingQuestionResponder(IChatClient chatClient, ILogger<OpenAiMeetingQuestionResponder> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
        _fallback = new KeywordMeetingQuestionResponder();
    }

    public async Task<string> AnswerAsync(MeetingQuestionContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, SystemPrompt),
                new(ChatRole.User, BuildUserPrompt(context))
            };

            var response = await _chatClient.GetResponseAsync(messages, cancellationToken: cancellationToken);
            var text = response.Text?.Trim();

            if (string.IsNullOrWhiteSpace(text))
                return await _fallback.AnswerAsync(context, cancellationToken);

            return text;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Falha ao responder pergunta por IA. Aplicando fallback determinístico (RNF07).");
            return await _fallback.AnswerAsync(context, cancellationToken);
        }
    }

    private static string BuildUserPrompt(MeetingQuestionContext context)
    {
        var lines = new List<string> { "Contexto da reunião (use apenas o que estiver preenchido):" };

        AppendIfPresent(lines, "Cliente", context.ClientName);
        AppendIfPresent(lines, "Empresa", context.CompanyName);
        AppendIfPresent(lines, "Responsável do cliente", context.RepresentativeName);
        lines.Add($"- Implantador: {context.ImplanterName}");
        lines.Add($"- Data e hora de início: {context.ScheduledAtLocal:dd/MM/yyyy 'às' HH:mm}");
        if (context.EndLocal is { } end)
            lines.Add($"- Horário de término: {end:dd/MM/yyyy 'às' HH:mm}");
        AppendIfPresent(lines, "Objetivo", context.Objective);
        AppendIfPresent(lines, "Link", context.MeetingLink);
        AppendIfPresent(lines, "Observações", context.Observations);

        lines.Add(string.Empty);
        lines.Add($"Pergunta do cliente: {context.Question}");

        return string.Join(Environment.NewLine, lines);
    }

    private static void AppendIfPresent(List<string> lines, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            lines.Add($"- {label}: {value}");
    }
}
