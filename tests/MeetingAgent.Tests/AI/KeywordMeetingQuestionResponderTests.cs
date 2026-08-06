using MeetingAgent.Application.AI;

namespace MeetingAgent.Tests.AI;

public sealed class KeywordMeetingQuestionResponderTests
{
    private static readonly DateTime Start = new(2026, 8, 15, 14, 0, 0, DateTimeKind.Utc);
    private readonly KeywordMeetingQuestionResponder _responder = new();

    private static MeetingQuestionContext Context(
        string question,
        string? link = "https://meet.google.com/abc-defg",
        string? objective = "Treinamento do módulo financeiro",
        string? representative = "João Silva")
        => new(
            question,
            ClientName: "João",
            CompanyName: "XPTO",
            RepresentativeName: representative,
            ImplanterName: "Carlos Souza",
            ScheduledAtLocal: Start,
            EndLocal: Start.AddHours(1),
            Objective: objective,
            MeetingLink: link,
            Observations: null);

    [Fact]
    public async Task AnswerAsync_WhenAskedForDate_ShouldReturnScheduledDate()
    {
        var reply = await _responder.AnswerAsync(Context("Qual a data da reunião?"));

        Assert.Contains("15/08/2026", reply);
    }

    [Fact]
    public async Task AnswerAsync_WhenAskedWhoImplants_ShouldReturnImplanter()
    {
        var reply = await _responder.AnswerAsync(Context("Quem vai fazer a implantação?"));

        Assert.Contains("Carlos Souza", reply);
    }

    [Fact]
    public async Task AnswerAsync_WhenAskedForObjective_ShouldReturnObjective()
    {
        var reply = await _responder.AnswerAsync(Context("Qual o objetivo dessa reunião?"));

        Assert.Contains("Treinamento do módulo financeiro", reply);
    }

    [Fact]
    public async Task AnswerAsync_WhenAskedForLink_ShouldReturnLink()
    {
        var reply = await _responder.AnswerAsync(Context("Me manda o link da reunião?"));

        Assert.Contains("https://meet.google.com/abc-defg", reply);
    }

    [Fact]
    public async Task AnswerAsync_WhenInformationIsMissing_ShouldNotInvent()
    {
        var reply = await _responder.AnswerAsync(Context("Qual o objetivo?", objective: null));

        Assert.Contains("Não encontrei o objetivo", reply);
    }

    [Fact]
    public async Task AnswerAsync_WhenQuestionIsUnrelated_ShouldReturnNaturalFallback()
    {
        var reply = await _responder.AnswerAsync(Context("Preciso levar algum material impresso?"));

        Assert.Contains("Não encontrei essa informação nos dados da reunião", reply);
    }
}
