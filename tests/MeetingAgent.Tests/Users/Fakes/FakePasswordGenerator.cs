using MeetingAgent.Application.Abstractions;

namespace MeetingAgent.Tests.Users.Fakes;

/// <summary>
/// Gerador determinístico: cada chamada devolve uma senha diferente (RF21) que cumpre a política
/// do Identity, e registra o tamanho solicitado.
/// </summary>
public sealed class FakePasswordGenerator : IPasswordGenerator
{
    private int _counter;

    public List<int> RequestedLengths { get; } = new();

    public string Generate(int length)
    {
        RequestedLengths.Add(length);
        _counter++;
        return $"Tmp#Senha{_counter}x";
    }
}
