using MeetingAgent.Application.AI;

namespace MeetingAgent.Tests.AI;

public sealed class MeetingContextExtractorTests
{
    private readonly MeetingContextExtractor _extractor = new();

    [Fact]
    public async Task ExtractAsync_WhenDescriptionIsStructured_ShouldMapAllLabels()
    {
        var description = string.Join(
            '\n',
            "Cliente: Empresa XPTO",
            "Responsável: João Silva",
            "Implantador: Carlos Souza",
            "Objetivo: Treinamento do módulo financeiro",
            "Link: https://meet.google.com/abc-defg",
            "Observação: Participação do time financeiro.");

        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("Empresa XPTO", result.CompanyName);
        Assert.Equal("João Silva", result.RepresentativeName);
        Assert.Equal("Carlos Souza", result.ImplanterName);
        Assert.Equal("Treinamento do módulo financeiro", result.Objective);
        Assert.Equal("https://meet.google.com/abc-defg", result.MeetingLink);
        Assert.Equal("Participação do time financeiro.", result.Observations);
    }

    [Fact]
    public async Task ExtractAsync_WhenLabelIsMissing_ShouldLeaveFieldNull()
    {
        var description = "Implantador: Carlos Souza";

        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("Carlos Souza", result.ImplanterName);
        Assert.Null(result.RepresentativeName);
        Assert.Null(result.Objective);
        Assert.Null(result.MeetingLink);
        Assert.Null(result.Observations);
    }

    [Fact]
    public async Task ExtractAsync_WhenDescriptionIsFreeText_ShouldNotInvent()
    {
        var description =
            "Reunião com a XPTO amanhã. O Carlos será o responsável pela implantação.";

        var result = await _extractor.ExtractAsync(description);

        Assert.Null(result.CompanyName);
        Assert.Null(result.RepresentativeName);
        Assert.Null(result.ImplanterName);
        Assert.Null(result.Objective);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExtractAsync_WhenDescriptionIsEmpty_ShouldReturnEmpty(string? description)
    {
        var result = await _extractor.ExtractAsync(description);

        Assert.Same(MeetingContextExtraction.Empty, result);
    }
}
