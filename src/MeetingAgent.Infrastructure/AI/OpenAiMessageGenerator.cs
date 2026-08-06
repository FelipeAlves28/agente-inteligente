using MeetingAgent.Application.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.AI;

/// <summary>
/// Geração da mensagem de confirmação por IA (RF03). Em caso de falha ou
/// resposta vazia, aplica o fallback determinístico por template (RNF07).
/// </summary>
public sealed class OpenAiMessageGenerator : IMessageGenerator
{
    private const string SystemPrompt =
        "Você é um assistente cordial de uma empresa de software responsável por confirmar " +
        "reuniões de implantação com clientes. Gere uma única mensagem curta, cordial e " +
        "profissional em português do Brasil confirmando a reunião e pedindo a confirmação de " +
        "presença. Não use emojis. Não invente informações além das fornecidas. " +
        "Nunca use marcadores de preenchimento entre colchetes ou chaves (por exemplo, " +
        "\"[Seu Nome]\" ou \"[Nome da Empresa]\"). Se uma informação não for fornecida, apenas " +
        "omita esse trecho. Ao assinar, use somente o nome do implantador informado; se ele não " +
        "existir, encerre sem assinatura.";

    private readonly IChatClient _chatClient;
    private readonly IMessageGenerator _fallback;
    private readonly ILogger<OpenAiMessageGenerator> _logger;

    public OpenAiMessageGenerator(IChatClient chatClient, ILogger<OpenAiMessageGenerator> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
        _fallback = new TemplateMessageGenerator();
    }

    public async Task<string> GenerateConfirmationAsync(
        MessageGenerationContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, SystemPrompt),
                new(ChatRole.User, BuildUserPrompt(context))
            };

            var response = await _chatClient.GetResponseAsync(messages, cancellationToken: cancellationToken);
            var text = MessageSanitizer.RemovePlaceholders(response.Text);

            if (string.IsNullOrWhiteSpace(text))
                return await _fallback.GenerateConfirmationAsync(context, cancellationToken);

            return text;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Falha ao gerar mensagem por IA. Aplicando fallback por template (RNF07).");
            return await _fallback.GenerateConfirmationAsync(context, cancellationToken);
        }
    }

    private static string BuildUserPrompt(MessageGenerationContext context)
    {
        var lines = new List<string>
        {
            $"Cliente: {context.ContactName ?? "(não informado)"}",
            $"Empresa: {context.CompanyName ?? "(não informada)"}",
            $"Implantador: {context.ImplanterName}",
            $"Data e hora: {context.ScheduledAtLocal:dd/MM/yyyy 'às' HH:mm}"
        };

        if (!string.IsNullOrWhiteSpace(context.RepresentativeName))
            lines.Add($"Responsável do cliente: {context.RepresentativeName}");

        if (!string.IsNullOrWhiteSpace(context.MeetingType))
            lines.Add($"Objetivo da reunião: {context.MeetingType}");

        if (!string.IsNullOrWhiteSpace(context.MeetingLink))
            lines.Add($"Link: {context.MeetingLink}");

        if (!string.IsNullOrWhiteSpace(context.Observations))
            lines.Add($"Observações: {context.Observations}");

        return string.Join(Environment.NewLine, lines);
    }
}
