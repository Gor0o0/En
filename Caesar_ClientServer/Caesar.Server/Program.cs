using System.Net;
using System.Net.Sockets;
using System.Text;
using Caesar.Common;

const int port = 5055;
var listener = new TcpListener(IPAddress.Any, port);
listener.Start();
Console.WriteLine($"Сервер запущен. Порт: {port}");
Console.WriteLine("Ожидание клиентов. Для остановки нажмите Ctrl+C.");

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    listener.Stop();
};

while (true)
{
    TcpClient client;
    try { client = await listener.AcceptTcpClientAsync(); }
    catch (SocketException) { break; }
    catch (ObjectDisposedException) { break; }

    _ = ProcessClientAsync(client);
}

async Task ProcessClientAsync(TcpClient client)
{
    string endpoint = client.Client.RemoteEndPoint?.ToString() ?? "неизвестный адрес";
    Console.WriteLine($"Подключился клиент: {endpoint}");

    using (client)
    using (var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true))
    using (var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
    {
        try
        {
            while (await reader.ReadLineAsync() is { } line)
            {
                Request? request = Protocol.Deserialize<Request>(line);
                if (request is null) continue;
                if (request.Exit) break;

                string encrypted = CaesarCipher.Encrypt(request.Text, request.Shift);
                WriteLog(endpoint, request);
                await writer.WriteLineAsync(Protocol.Serialize(new Response(encrypted)));
                Console.WriteLine($"Запрос от {endpoint}: сдвиг {request.Shift}, зашифровано.");
            }
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Соединение с {endpoint} прервано: {ex.Message}");
        }
    }

    Console.WriteLine($"Клиент отключился: {endpoint}");
}

static void WriteLog(string endpoint, Request request)
{
    string logFolder = Path.Combine(AppContext.BaseDirectory, "logs");
    Directory.CreateDirectory(logFolder);
    string logPath = Path.Combine(logFolder, "requests.log");
    string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {endpoint} | Сдвиг: {request.Shift} | Текст: {request.Text}{Environment.NewLine}";
    lock (typeof(Program)) File.AppendAllText(logPath, entry, Encoding.UTF8);
}
