namespace MeetingAgent.Application.Abstractions;

/// <summary>
/// Gera senhas temporárias aleatórias e seguras (RF21).
/// </summary>
public interface IPasswordGenerator
{
    string Generate(int length);
}
