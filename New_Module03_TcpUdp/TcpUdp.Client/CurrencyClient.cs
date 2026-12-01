using System.Net.Sockets;
using System.Text;
using TcpUdp.Shared;
using Message = TcpUdp.Shared.Message;

namespace TcpUdp.Client;

public sealed class CurrencyClient : IAsyncDisposable
{
    private TcpClient? client;
    private StreamReader? reader;
    private StreamWriter? writer;

    public async Task<string> ConnectAsync(string host, int port, string username, string password, CancellationToken token = default)
    {
        client = new TcpClient();
        await client.ConnectAsync(host, port, token);
        reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
        writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
        await SendAsync(new Message("AUTH", User: username, Password: password));
        Message response = await ReceiveAsync(token);
        if (response.Type != "AUTH_OK")
        {
            await DisconnectAsync();
            throw new InvalidOperationException(response.Text ?? "Вход отклонён.");
        }
        return response.Text ?? "Подключено.";
    }

    public async Task<Message> RequestRateAsync(string from, string to, CancellationToken token = default)
    {
        await SendAsync(new Message("RATE", From: from, To: to));
        return await ReceiveAsync(token);
    }

    public async Task DisconnectAsync()
    {
        if (writer is not null)
        {
            try { await SendAsync(new Message("QUIT")); } catch (IOException) { }
        }
        client?.Dispose(); client = null; reader = null; writer = null;
    }

    private Task SendAsync(Message message) => writer!.WriteLineAsync(Protocol.Encode(message));

    private async Task<Message> ReceiveAsync(CancellationToken token)
    {
        string? line = await reader!.ReadLineAsync(token);
        return line is null ? throw new IOException("Соединение с сервером закрыто.") : Protocol.Decode(line)!;
    }

    public async ValueTask DisposeAsync() => await DisconnectAsync();
}
