using System.Net.Sockets;
using System.Text;
using Chat.Shared;
namespace Chat.Client;
public sealed class ChatConnection : IAsyncDisposable
{
    private TcpClient? client; private StreamReader? reader; private StreamWriter? writer; private readonly SemaphoreSlim gate = new(1, 1);
    public event Action<Packet>? Received;
    public async Task<Packet> ConnectAsync(string host, int port, string user, string password, bool register = false)
    {
        client = new TcpClient(); await client.ConnectAsync(host, port); reader = new(client.GetStream(), Encoding.UTF8, leaveOpen: true); writer = new(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
        await writer.WriteLineAsync(Wire.Encode(new(register ? "REGISTER" : "AUTH", User: user, Password: password)));
        Packet result = Wire.Decode(await reader.ReadLineAsync() ?? "") ?? new("ERROR", Text: "Нет ответа от сервера."); if (result.Type == "AUTH_OK") _ = ReadAsync(); return result;
    }
    public async Task SendAsync(Packet packet) { if (writer is null) return; await gate.WaitAsync(); try { await writer.WriteLineAsync(Wire.Encode(packet)); } finally { gate.Release(); } }
    private async Task ReadAsync() { try { while (reader is not null && await reader.ReadLineAsync() is { } line) { var p = Wire.Decode(line); if (p is not null) Received?.Invoke(p); } } catch (IOException) { Received?.Invoke(new("INFO", Text: "Соединение закрыто.")); } }
    public ValueTask DisposeAsync() { client?.Dispose(); client = null; reader?.Dispose(); reader = null; writer?.Dispose(); writer = null; return ValueTask.CompletedTask; }
}
