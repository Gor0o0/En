using System.Net.Sockets;
using System.Text;
using Rps.Shared;

Console.Write("Адрес сервера [127.0.0.1]: "); string host = Console.ReadLine() is { Length: > 0 } h ? h : "127.0.0.1";
using var client = new TcpClient();
try { await client.ConnectAsync(host, 5058); } catch (SocketException) { Console.WriteLine("Не удалось подключиться. Запустите сервер первым."); return; }
using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
using var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
Packet? start = await ReadAsync(reader); if (start?.Type != "START") { Console.WriteLine(start?.Text ?? "Сервер закрыл соединение."); return; }
Console.WriteLine($"Режим {start.Mode}. {start.Text}"); bool computer = start.Mode != "H-H";
while (await ReadAsync(reader) is { } packet)
{
    switch (packet.Type)
    {
        case "PROMPT":
            string action = computer ? Random.Shared.Next(5).ToString() : Choose();
            string value = action switch { "D" => "DRAW", "R" => "RESIGN", _ => Wire.Moves[int.Parse(action) - 1] };
            Console.WriteLine(computer ? $"Компьютер выбрал: {value}" : $"Игра {packet.Game}, раунд {packet.Round}: ваш выбор — {value}");
            await writer.WriteLineAsync(Wire.Encode(new Packet("ACTION", Value: value)));
            break;
        case "DRAW_OFFER":
            bool accept = computer || Ask("Сервер предлагает ничью. Принять? (д/н): ");
            await writer.WriteLineAsync(Wire.Encode(new Packet("DRAW_DECISION", Value: accept ? "ACCEPT" : "REJECT")));
            break;
        case "ROUND_RESULT": case "GAME_RESULT": case "MATCH_RESULT": case "DRAW_RESULT":
            Console.WriteLine(packet.Text ?? $"Сервер: {packet.Type}"); break;
        case "END": return;
    }
}

static string Choose()
{
    while (true) { Console.Write("Ваш ход [1 Камень, 2 Ножницы, 3 Бумага, 4 Ящерица, 5 Спок, D ничья, R сдаюсь]: ");
        string? s = Console.ReadLine()?.Trim().ToUpperInvariant(); if (s is "D" or "R") return s; if (int.TryParse(s, out int i) && i is >= 1 and <= 5) return s; }
}
static bool Ask(string text) { Console.Write(text); return Console.ReadLine()?.Trim().ToLowerInvariant() is "д" or "да" or "y" or "yes"; }
static async Task<Packet?> ReadAsync(StreamReader reader) { string? line = await reader.ReadLineAsync(); return line is null ? null : Wire.Decode(line); }
