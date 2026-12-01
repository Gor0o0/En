using System.Text.Json;

namespace TcpUdp.Shared;

public sealed record Message(string Type, string? User = null, string? Password = null,
    string? From = null, string? To = null, string? Text = null, decimal? Rate = null);

public static class Protocol
{
    public static string Encode(Message message) => JsonSerializer.Serialize(message);

    public static Message? Decode(string line) => JsonSerializer.Deserialize<Message>(line);

    public static readonly IReadOnlyDictionary<(string From, string To), decimal> Rates =
        new Dictionary<(string, string), decimal>
        {
            [("USD", "EUR")] = 0.92m, [("EUR", "USD")] = 1.09m,
            [("USD", "RUB")] = 90m, [("RUB", "USD")] = 0.0111m,
            [("EUR", "RUB")] = 98m, [("RUB", "EUR")] = 0.0102m
        };
}
