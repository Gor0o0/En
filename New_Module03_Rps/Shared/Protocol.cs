using System.Text.Json;
namespace Rps.Shared;
public sealed record Packet(string Type, string? Mode = null, int Game = 0, int Round = 0,
    string? Value = null, string? Text = null, string? ServerMove = null, string? ClientMove = null);
public static class Wire
{
    public static string Encode(Packet packet) => JsonSerializer.Serialize(packet);
    public static Packet? Decode(string line) => JsonSerializer.Deserialize<Packet>(line);
    public static readonly string[] Moves = ["Камень", "Ножницы", "Бумага", "Ящерица", "Спок"];
    public static int Compare(string a, string b)
    {
        if (a == b) return 0;
        int[,] beats = { {0,1,0,1,0}, {0,0,1,1,0}, {1,0,0,0,1}, {0,0,1,0,1}, {1,1,0,0,0} };
        int ai = Array.IndexOf(Moves, a), bi = Array.IndexOf(Moves, b); return ai >= 0 && bi >= 0 ? beats[ai, bi] : 0;
    }
}
