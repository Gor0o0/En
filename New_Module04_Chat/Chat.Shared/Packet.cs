using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Chat.Shared;
public sealed record Packet(string Type, string? User = null, string? Password = null, string? From = null,
    string? To = null, string? Room = null, string? Text = null, bool IsAdmin = false);
public static class Wire
{
    public static string Encode(Packet packet) => JsonSerializer.Serialize(packet);
    public static Packet? Decode(string line) => JsonSerializer.Deserialize<Packet>(line);
    public static string HashPassword(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
