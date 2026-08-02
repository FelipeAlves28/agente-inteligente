using System.Security.Cryptography;
using MeetingAgent.Application.Abstractions;

namespace MeetingAgent.Application.Users;

/// <summary>
/// Gera senhas temporárias criptograficamente aleatórias, garantindo minúscula,
/// maiúscula, dígito e caractere especial, e evitando caracteres ambíguos (RF21).
/// </summary>
public sealed class TemporaryPasswordGenerator : IPasswordGenerator
{
    private const int MinimumLength = 8;
    private const string Lowercase = "abcdefghijkmnpqrstuvwxyz";
    private const string Uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Digits = "23456789";
    private const string Special = "!@#$%*?-_";
    private const string All = Lowercase + Uppercase + Digits + Special;

    public string Generate(int length)
    {
        var effectiveLength = Math.Max(length, MinimumLength);
        var characters = new char[effectiveLength];

        characters[0] = Pick(Lowercase);
        characters[1] = Pick(Uppercase);
        characters[2] = Pick(Digits);
        characters[3] = Pick(Special);

        for (var index = 4; index < effectiveLength; index++)
            characters[index] = Pick(All);

        Shuffle(characters);
        return new string(characters);
    }

    private static char Pick(string set)
        => set[RandomNumberGenerator.GetInt32(set.Length)];

    private static void Shuffle(char[] characters)
    {
        for (var index = characters.Length - 1; index > 0; index--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
            (characters[index], characters[swapIndex]) = (characters[swapIndex], characters[index]);
        }
    }
}
