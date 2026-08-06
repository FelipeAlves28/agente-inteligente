using MeetingAgent.Application.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace MeetingAgent.Infrastructure.AI;

/// <summary>
/// Extração do contexto da reunião por IA (RF27/RF38) com saída estruturada, capaz de
/// interpretar descrições em texto livre. Em caso de falha ou resposta vazia, aplica o
/// fallback determinístico por rótulos (RNF07).
/// </summary>
public sealed class OpenAiMeetingContextExtractor : IMeetingContextExtractor
{
    private const string SystemPrompt =
        "Você extrai informações da descrição de um evento de reunião de implantação. " +
        "A descrição pode ser estruturada (rótulos como Cliente, Responsável, Implantador, " +
        "Objetivo, Link, Telefone/WhatsApp, Observação) ou texto livre. Extraia apenas o que estiver presente. " +
        "O nome da empresa pode vir sem dois-pontos (ex.: 'Empresa J.A REFORMAS LTDA') ou como uma linha " +
        "terminada em sufixo jurídico (LTDA, EIRELI, EPP, ME, MEI); nesse caso, extraia o nome sem a palavra 'Empresa'. " +
        "Nunca invente dados: se uma informação não existir, deixe o campo vazio. " +
        "Não extraia data e horário — apenas os campos textuais.";

    private readonly IChatClient _chatClient;
    private readonly IMeetingContextExtractor _fallback;
    private readonly ILogger<OpenAiMeetingContextExtractor> _logger;

    public OpenAiMeetingContextExtractor(IChatClient chatClient, ILogger<OpenAiMeetingContextExtractor> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
        _fallback = new MeetingContextExtractor();
    }

    public async Task<MeetingContextExtraction> ExtractAsync(
        string? description,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(description))
            return MeetingContextExtraction.Empty;

        try
        {
            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, SystemPrompt),
                new(ChatRole.User, $"Descrição do evento:{Environment.NewLine}{description}")
            };

            var response = await _chatClient.GetResponseAsync<ContextResponse>(
                messages,
                cancellationToken: cancellationToken);

            if (!response.TryGetResult(out var parsed))
                return await _fallback.ExtractAsync(description, cancellationToken);

            return new MeetingContextExtraction(
                ClientName: NullIfEmpty(parsed.ClientName),
                CompanyName: NullIfEmpty(parsed.CompanyName),
                RepresentativeName: NullIfEmpty(parsed.RepresentativeName),
                ImplanterName: NullIfEmpty(parsed.ImplanterName),
                Objective: NullIfEmpty(parsed.Objective),
                MeetingLink: NullIfEmpty(parsed.MeetingLink),
                Phone: NullIfEmpty(parsed.Phone),
                Observations: NullIfEmpty(parsed.Observations),
                AdditionalNotes: NullIfEmpty(parsed.AdditionalNotes));
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Falha ao extrair contexto por IA. Aplicando fallback determinístico (RNF07).");
            return await _fallback.ExtractAsync(description, cancellationToken);
        }
    }

    private static string? NullIfEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record ContextResponse(
        string? ClientName,
        string? CompanyName,
        string? RepresentativeName,
        string? ImplanterName,
        string? Objective,
        string? MeetingLink,
        string? Phone,
        string? Observations,
        string? AdditionalNotes);
}
