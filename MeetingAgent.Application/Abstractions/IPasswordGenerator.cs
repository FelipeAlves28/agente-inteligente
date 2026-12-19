namespace MeetingAgent.Application.Abstractions;

public interface IPasswordGenerator
{
    string Generate(int length);
}
