using MeetingAgent.Application.Abstractions;

namespace MeetingAgent.Tests.Users.Fakes;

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
