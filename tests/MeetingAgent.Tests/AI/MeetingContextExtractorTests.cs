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
            "Telefone: (11) 98888-7777",
            "Observação: Participação do time financeiro.");

        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("Empresa XPTO", result.CompanyName);
        Assert.Equal("João Silva", result.RepresentativeName);
        Assert.Equal("Carlos Souza", result.ImplanterName);
        Assert.Equal("Treinamento do módulo financeiro", result.Objective);
        Assert.Equal("https://meet.google.com/abc-defg", result.MeetingLink);
        Assert.Equal("(11) 98888-7777", result.Phone);
        Assert.Equal("Participação do time financeiro.", result.Observations);
    }

    [Theory]
    [InlineData("Telefone")]
    [InlineData("Fone")]
    [InlineData("Tel")]
    [InlineData("Celular")]
    [InlineData("WhatsApp")]
    [InlineData("Zap")]
    public async Task ExtractAsync_WhenPhoneLabelVaries_ShouldMapPhone(string label)
    {
        var description = $"{label}: (11) 98888-7777";

        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("(11) 98888-7777", result.Phone);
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
    public async Task ExtractAsync_WhenCompanyLabelHasNoColon_ShouldExtractCompany()
    {
        var description = "Empresa J.A REFORMAS E REVESTIMENTOS LTDA";

        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("J.A REFORMAS E REVESTIMENTOS LTDA", result.CompanyName);
    }

    [Theory]
    [InlineData("Razão Social: J.A REFORMAS LTDA")]
    [InlineData("Razão Social J.A REFORMAS LTDA")]
    [InlineData("Nome Jurídico: J.A REFORMAS LTDA")]
    [InlineData("Nome Jurídico J.A REFORMAS LTDA")]
    public async Task ExtractAsync_WhenCompanyUsesLegalNameLabel_ShouldExtractCompany(string description)
    {
        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("J.A REFORMAS LTDA", result.CompanyName);
    }

    [Fact]
    public async Task ExtractAsync_WhenCompanyHasLegalSuffixWithoutLabel_ShouldExtractCompany()
    {
        var description = string.Join('\n', "Reunião 01", "ACME REVESTIMENTOS LTDA", "Objetivo: onboarding");

        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("ACME REVESTIMENTOS LTDA", result.CompanyName);
    }

    [Fact]
    public async Task ExtractAsync_WhenDescriptionIsBookedByTemplate_ShouldExtractCompany()
    {
        var description = string.Join(
            '\n',
            "Booked by",
            "João Paulo de Oliveira",
            "felipeluizalves78@gmail.com",
            "41 99193-7037",
            "Empresa J.A REFORMAS E REVESTIMENTOS LTDA",
            "Reunião 01",
            "Nesta reunião lhe mostraremos os primeiros passos para o seu sucesso com o Obra Prima!");

        var result = await _extractor.ExtractAsync(description);

        Assert.Equal("J.A REFORMAS E REVESTIMENTOS LTDA", result.CompanyName);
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
