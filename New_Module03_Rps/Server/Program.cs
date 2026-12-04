using System.Net;
using System.Net.Sockets;
using System.Text;
using Rps.Shared;

Console.WriteLine("TCP-сервер — Камень-Ножницы-Бумага-Ящерица-Спок");
Console.Write("Режим: 1 — человек/человек, 2 — человек/компьютер, 3 — компьютер/компьютер [1]: ");
string mode = Console.ReadLine() switch { "2" => "H-C", "3" => "C-C", _ => "H-H" };
Console.Write("Количество игр в матче [3]: "); int games = int.TryParse(Console.ReadLine(), out int n) ? Math.Clamp(n, 1, 20) : 3;
const int port = 5058;
var listener = new TcpListener(IPAddress.Any, port); listener.Start();
Console.WriteLine($"Слушаю порт {port}; режим {mode}. Запустите клиент.");
using TcpClient client = await listener.AcceptTcpClientAsync(); listener.Stop();
Console.WriteLine($"Игрок подключился: {client.Client.RemoteEndPoint}");
using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
using var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
await writer.WriteLineAsync(Wire.Encode(new Packet("START", Mode: mode, Text: $"Матч из {games} игр; каждая до 5 раундов.")));
int serverWins = 0, clientWins = 0, draws = 0; var popularity = Wire.Moves.ToDictionary(x => x, _ => 0); var gameResults = new List<string>();
for (int game = 1; game <= games; game++)
{
    DateTime started = DateTime.UtcNow; int sw = 0, cw = 0; bool serverResigned = false, clientResigned = false; var rounds = new List<string>();
    for (int round = 1; round <= 5; round++)
    {
        string serverMove = mode == "C-C" ? RandomMove() : ReadServerAction();
        if (serverMove == "RESIGN") { serverResigned = true; rounds.Add($"Раунд {round}: сервер признал поражение."); break; }
        await writer.WriteLineAsync(Wire.Encode(new Packet("PROMPT", Mode: mode, Game: game, Round: round)));
        Packet? answer = await ReceiveAsync(reader); if (answer is null) { Console.WriteLine("Клиент отключился."); return; }
        if (answer.Value == "RESIGN") { clientResigned = true; rounds.Add($"Раунд {round}: клиент признал поражение."); break; }
        string clientMove = answer.Value ?? "";
        if (serverMove == "DRAW" || clientMove == "DRAW")
        {
            if (serverMove == "DRAW" && clientMove == "DRAW") { draws++; rounds.Add($"Раунд {round}: ничья согласована."); await writer.WriteLineAsync(Wire.Encode(new Packet("DRAW_RESULT", Game: game, Round: round, Text: "Ничья согласована."))); break; }
            bool serverOffered = serverMove == "DRAW";
            if (serverOffered)
            {
                await writer.WriteLineAsync(Wire.Encode(new Packet("DRAW_OFFER", Game: game, Round: round)));
                Packet? decision = await ReceiveAsync(reader); if (decision?.Value == "ACCEPT") { draws++; rounds.Add($"Раунд {round}: ничья согласована."); await writer.WriteLineAsync(Wire.Encode(new Packet("DRAW_RESULT", Game: game, Round: round, Text: "Ничья согласована."))); break; }
                serverMove = mode == "C-C" ? RandomMove() : ReadServerAction();
            }
            else
            {
                bool accept = mode == "C-C" || Ask("Клиент предлагает ничью. Принять? (д/н): ");
                await writer.WriteLineAsync(Wire.Encode(new Packet("DRAW_DECISION", Value: accept ? "ACCEPT" : "REJECT", Game: game, Round: round)));
                if (accept) { draws++; rounds.Add($"Раунд {round}: ничья согласована."); break; }
                await writer.WriteLineAsync(Wire.Encode(new Packet("PROMPT", Mode: mode, Game: game, Round: round, Text: "Предложение отклонено; выберите фигуру.")));
                answer = await ReceiveAsync(reader); if (answer is null) return;
                if (answer.Value == "RESIGN") { clientResigned = true; break; } clientMove = answer.Value ?? "";
            }
        }
        if (!Wire.Moves.Contains(serverMove) || !Wire.Moves.Contains(clientMove)) continue;
        popularity[serverMove]++; popularity[clientMove]++; int result = Wire.Compare(serverMove, clientMove);
        if (result > 0) sw++; else if (result == 0) { sw++; cw++; } else cw++;
        string roundResult = result == 0 ? "ничья" : result > 0 ? "победа сервера" : "победа клиента";
        string summary = $"Раунд {round}: сервер — {serverMove}, клиент — {clientMove}; {roundResult} ({sw}:{cw}).";
        rounds.Add(summary); Console.WriteLine(summary);
        await writer.WriteLineAsync(Wire.Encode(new Packet("ROUND_RESULT", Game: game, Round: round, ServerMove: serverMove, ClientMove: clientMove, Text: summary)));
    }
    if (serverResigned) cw = Math.Max(cw, sw + 1);
    if (clientResigned) sw = Math.Max(sw, cw + 1);
    string gameResult = serverResigned ? "Победа клиента" : clientResigned ? "Победа сервера" : sw == cw ? "Ничья" : sw > cw ? "Победа сервера" : "Победа клиента";
    if (gameResult == "Победа сервера") serverWins++; else if (gameResult == "Победа клиента") clientWins++; else draws++;
    string report = $"Игра {game}: {gameResult}, счёт {sw}:{cw}, длительность {DateTime.UtcNow - started:mm\\:ss}.\n" + string.Join("\n", rounds);
    gameResults.Add(report); Console.WriteLine(report); await writer.WriteLineAsync(Wire.Encode(new Packet("GAME_RESULT", Game: game, Text: report)));
}
string most = popularity.OrderByDescending(x => x.Value).First().Key, least = popularity.OrderBy(x => x.Value).First().Key;
string match = serverWins == clientWins ? "Ничья" : serverWins > clientWins ? "Победа сервера" : "Победа клиента";
string finalReport = string.Join("\n\n", gameResults) + $"\n\nИТОГ МАТЧА: {match} ({serverWins}:{clientWins}); самая популярная фигура: {most}; самая непопулярная: {least}.";
Console.WriteLine(finalReport); await writer.WriteLineAsync(Wire.Encode(new Packet("MATCH_RESULT", Text: finalReport))); await writer.WriteLineAsync(Wire.Encode(new Packet("END")));

static string ReadServerAction()
{
    while (true) { Console.Write("Ход [1 Камень, 2 Ножницы, 3 Бумага, 4 Ящерица, 5 Спок, D ничья, R сдаюсь]: ");
        string? value = Console.ReadLine()?.Trim().ToUpperInvariant(); if (value == "D") return "DRAW"; if (value == "R") return "RESIGN";
        if (int.TryParse(value, out int i) && i is >= 1 and <= 5) return Wire.Moves[i - 1]; }
}
static string RandomMove() => Wire.Moves[Random.Shared.Next(Wire.Moves.Length)];
static bool Ask(string text) { Console.Write(text); return Console.ReadLine()?.Trim().ToLowerInvariant() is "д" or "да" or "y" or "yes"; }
static async Task<Packet?> ReceiveAsync(StreamReader reader) { string? line = await reader.ReadLineAsync(); return line is null ? null : Wire.Decode(line); }
