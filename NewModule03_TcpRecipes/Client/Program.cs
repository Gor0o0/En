using System.Net.Sockets;
using System.Text;
using Recipe.Common;

using var client = new TcpClient();
try { await client.ConnectAsync("127.0.0.1", 5056); }
catch (SocketException) { Console.WriteLine("Сначала запустите сервер (порт 5056)."); return; }
using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
using var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
Console.WriteLine("Введите продукты через запятую; пустая строка — выход.");
while (true)
{
    Console.Write("Продукты: ");
    string? line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line))
    {
        await writer.WriteLineAsync(Wire.Encode(new Request(Array.Empty<string>(), true)));
        break;
    }
    await writer.WriteLineAsync(Wire.Encode(new Request(line.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))));
    var responseLine = await reader.ReadLineAsync();
    if (responseLine is null) break;
    var response = Wire.Decode<Response>(responseLine)!;
    if (response.Error is not null) Console.WriteLine(response.Error);
    else if (response.Recipes.Length == 0) Console.WriteLine("Подходящих рецептов нет.");
    else foreach (string recipe in response.Recipes) Console.WriteLine(recipe);
}
