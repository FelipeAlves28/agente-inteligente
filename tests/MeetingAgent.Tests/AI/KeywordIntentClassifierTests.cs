using MeetingAgent.Application.AI;
using MeetingAgent.Domain.Conversations;

namespace MeetingAgent.Tests.AI;

public sealed class KeywordIntentClassifierTests
{
    private readonly KeywordIntentClassifier _classifier = new();

    [Theory]
    [InlineData("Sim, pode confirmar!")]
    [InlineData("confirmado")]
    [InlineData("Ok, combinado")]
    [InlineData("Estarei presente")]
    // Gírias de confirmação (RF57).
    [InlineData("Fechou!")]
    [InlineData("Demorô")]
    [InlineData("Tranquilo")]
    [InlineData("Pode pá")]
    public async Task ClassifyAsync_WhenMessageAgrees_ShouldReturnConfirm(string message)
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest(message));

        Assert.Equal(IntentType.Confirm, result.Intent);
        Assert.True(result.Confidence >= 0.7);
    }

    [Theory]
    [InlineData("Podemos remarcar para outro dia?")]
    [InlineData("Preciso reagendar")]
    [InlineData("Não consigo nesse horário, tem outro?")]
    // Gírias e formas informais de reagendamento (RF57).
    [InlineData("Tem como jogar pra amanhã?")]
    [InlineData("Não vai dar pra mim nesse horário")]
    public async Task ClassifyAsync_WhenMessageAsksNewDate_ShouldReturnReschedule(string message)
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest(message));

        Assert.Equal(IntentType.Reschedule, result.Intent);
    }

    [Theory]
    [InlineData("Quero cancelar a reunião")]
    [InlineData("Vamos desmarcar")]
    public async Task ClassifyAsync_WhenMessageCancels_ShouldReturnCancel(string message)
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest(message));

        Assert.Equal(IntentType.Cancel, result.Intent);
    }

    [Fact]
    public async Task ClassifyAsync_WhenMessageWarnsDelay_ShouldReturnDelayNotice()
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest("Vou me atrasar uns 10 minutos"));

        Assert.Equal(IntentType.DelayNotice, result.Intent);
    }

    [Fact]
    public async Task ClassifyAsync_WhenMessageAsksQuestion_ShouldReturnQuestion()
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest("Qual é o link da reunião?"));

        Assert.Equal(IntentType.Question, result.Intent);
    }

    [Theory]
    [InlineData("Oi")]
    [InlineData("Olá")]
    [InlineData("Oiee 😊")]
    [InlineData("Oiii")]
    [InlineData("Bom dia!")]
    [InlineData("Boa tarde")]
    [InlineData("Opa")]
    [InlineData("Oi, tudo bem?")]
    [InlineData("Tudo bem?")]
    public async Task ClassifyAsync_WhenMessageIsGreeting_ShouldReturnGreeting(string message)
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest(message));

        Assert.Equal(IntentType.Greeting, result.Intent);
    }

    [Fact]
    public async Task ClassifyAsync_WhenGreetingIncludesQuestion_ShouldReturnQuestion()
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest("Oi! Qual a data da reunião?"));

        Assert.Equal(IntentType.Question, result.Intent);
    }

    [Fact]
    public async Task ClassifyAsync_WhenGreetingIncludesConfirmation_ShouldReturnConfirm()
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest("Bom dia, pode confirmar!"));

        Assert.Equal(IntentType.Confirm, result.Intent);
    }

    [Fact]
    public async Task ClassifyAsync_WhenMessageIsAmbiguous_ShouldReturnNotUnderstoodWithLowConfidence()
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest("asdfgh"));

        Assert.Equal(IntentType.NotUnderstood, result.Intent);
        Assert.True(result.Confidence < 0.5);
    }

    [Fact]
    public async Task ClassifyAsync_WhenMessageIsEmpty_ShouldReturnNotUnderstood()
    {
        var result = await _classifier.ClassifyAsync(new IntentClassificationRequest("   "));

        Assert.Equal(IntentType.NotUnderstood, result.Intent);
    }
}
