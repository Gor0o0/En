using System.Net.Sockets;
using System.Text;
using Caesar.Common;

const string host = "127.0.0.1";
const int port = 5055;

Console.WriteLine("Клиент шифра Цезаря");
Console.WriteLine($"Подключение к {host}:{port}...");

using var client = new TcpClient();
try
{
    await client.ConnectAsync(host, port);
}
catch (SocketException)
{
    Console.WriteLine("Сервер не отвечает. Сначала запустите Start-ClientServer.bat.");
    return;
}

using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
using var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };

while (true)
{
    Console.Write("Введите текст (пустая строка — выход): ");
    string? text = Console.ReadLine();
    if (string.IsNullOrEmpty(text))
    {
        await writer.WriteLineAsync(Protocol.Serialize(new Request(string.Empty, 0, Exit: true)));
        break;
    }

    Console.Write("Введите сдвиг (целое число): ");
    if (!int.TryParse(Console.ReadLine(), out int shift))
    {
        Console.WriteLine("Сдвиг должен быть целым числом.");
        continue;
    }

    await writer.WriteLineAsync(Protocol.Serialize(new Request(text, shift)));
    string? line = await reader.ReadLineAsync();
    if (line is null)
    {
        Console.WriteLine("Сервер закрыл соединение.");
        break;
    }

    Response? response = Protocol.Deserialize<Response>(line);
    Console.WriteLine($"Зашифрованный текст: {response?.Text}");
    Console.WriteLine();
}

Console.WriteLine("Клиент завершил работу.");
