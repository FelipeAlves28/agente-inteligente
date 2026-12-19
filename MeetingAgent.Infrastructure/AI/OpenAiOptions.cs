namespace MeetingAgent.Infrastructure.AI;

public sealed class OpenAiOptions
{
    public const string SectionName = "OpenAI";

    public string? ApiKey { get; set; }

    public string Model { get; set; } = "gpt-4o-mini";

    public string TranscriptionModel { get; set; } = "whisper-1";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
