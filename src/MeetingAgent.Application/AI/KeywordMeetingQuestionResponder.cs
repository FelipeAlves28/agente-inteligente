using System.Globalization;
using System.Text;

namespace MeetingAgent.Application.AI;

/// <summary>
/// Resposta a perguntas por palavras-chave (RNF07), usada como fallback quando a IA não está
/// configurada ou indisponível. Determinística, insensível a acentos e caixa. Responde apenas
/// com dados reais do contexto (RF29) e reconhece a ausência de informação sem inventá-la (RF39).
/// </summary>
public sealed class KeywordMeetingQuestionResponder : IMeetingQuestionResponder
{
    private const string NotFoundReply =
        "Não encontrei essa informação nos dados da reunião. Posso te ajudar com a data, horário ou link da reunião?";

    private static readonly string[] LinkKeywords = { "link", "url", "acesso", "acessar", "sala", "entrar" };
    private static readonly string[] EndKeywords = { "termina", "termino", "fim", "acaba", "duracao", "quanto tempo" };
    private static readonly string[] TimeKeywords = { "horario", "hora", "horas" };
    private static readonly string[] DateKeywords = { "data", "dia", "quando" };
    private static readonly string[] ImplanterKeywords = { "implantador", "implantacao", "consultor", "quem" };
    private static readonly string[] RepresentativeKeywords = { "representante", "responsavel do cliente", "contato" };
    private static readonly string[] ObjectiveKeywords = { "objetivo", "assunto", "tema", "motivo", "sobre o que", "pra que", "para que" };
    private static readonly string[] ObservationKeywords = { "observacao", "observacoes", "detalhe", "detalhes" };

    public Task<string> AnswerAsync(MeetingQuestionContext context, CancellationToken cancellationToken = default)
    {
        var question = Normalize(context.Question);
        var reply = Resolve(context, question);
        return Task.FromResult(reply);
    }

    private static string Resolve(MeetingQuestionContext context, string question)
    {
        if (ContainsAny(question, LinkKeywords))
            return context.MeetingLink is { } link
                ? $"Claro! Você pode acessar a reunião por aqui: {link}"
                : "Ainda não tenho o link da reunião nos dados. Posso te ajudar com a data ou o horário?";

        if (ContainsAny(question, EndKeywords))
            return context.EndLocal is { } end
                ? $"A reunião tem término previsto para as {end:HH:mm}."
                : "Não tenho o horário de término nos dados dessa reunião.";

        if (ContainsAny(question, TimeKeywords))
            return $"Nossa reunião está marcada para {context.ScheduledAtLocal:dd/MM} às {context.ScheduledAtLocal:HH:mm}.";

        if (ContainsAny(question, DateKeywords))
            return $"Nossa reunião está agendada para {context.ScheduledAtLocal:dd/MM/yyyy} às {context.ScheduledAtLocal:HH:mm}.";

        if (ContainsAny(question, RepresentativeKeywords))
            return context.RepresentativeName is { } representative
                ? $"O responsável pelo lado do cliente é {representative}."
                : "Não tenho o nome do responsável do cliente nos dados dessa reunião.";

        if (ContainsAny(question, ImplanterKeywords))
            return $"O responsável pela implantação será o {context.ImplanterName}.";

        if (ContainsAny(question, ObjectiveKeywords))
            return context.Objective is { } objective
                ? $"Essa reunião está relacionada a {objective}."
                : "Não encontrei o objetivo registrado nos dados da reunião.";

        if (ContainsAny(question, ObservationKeywords))
            return context.Observations is { } observations
                ? $"Sobre a reunião: {observations}"
                : "Não há observações registradas nos dados dessa reunião.";

        return NotFoundReply;
    }

    private static bool ContainsAny(string normalizedQuestion, string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (normalizedQuestion.Contains(keyword, StringComparison.Ordinal))
                return true;
        }

        return false;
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
