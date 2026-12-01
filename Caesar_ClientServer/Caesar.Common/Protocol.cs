using System.Text.Json;

namespace Caesar.Common;

public sealed record Request(string Text, int Shift, bool Exit = false);
public sealed record Response(string Text, bool IsError = false);

public static class Protocol
{
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value);
    public static T? Deserialize<T>(string line) => JsonSerializer.Deserialize<T>(line);
}

public static class CaesarCipher
{
    private const string EnglishLower = "abcdefghijklmnopqrstuvwxyz";
    private const string RussianLower = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";

    public static string Encrypt(string text, int shift)
    {
        return string.Concat(text.Select(character => ShiftCharacter(character, shift)));
    }

    private static char ShiftCharacter(char character, int shift)
    {
        string alphabet = char.IsUpper(character)
            ? char.IsAsciiLetter(character) ? EnglishLower.ToUpperInvariant() : RussianLower.ToUpperInvariant()
            : char.IsAsciiLetter(character) ? EnglishLower : RussianLower;

        int index = alphabet.IndexOf(character);
        if (index < 0) return character;

        int shifted = ((index + shift) % alphabet.Length + alphabet.Length) % alphabet.Length;
        return alphabet[shifted];
    }
}
