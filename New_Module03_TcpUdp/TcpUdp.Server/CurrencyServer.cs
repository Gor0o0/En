using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TcpUdp.Shared;
using Message = TcpUdp.Shared.Message;

namespace TcpUdp.Server;

internal sealed class CurrencyServer
{
    private readonly ConcurrentDictionary<string, string> users = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, DateTime> cooldowns = new(StringComparer.Ordinal);
    private TcpListener? listener;
    private SemaphoreSlim? connections;
    private CancellationTokenSource? cancellation;
    private int requestLimit;

    public event Action<string>? Log;
    public bool IsRunning => listener is not null;

    public void AddUser(string username, string password) => users[username] = password;

    public void Start(int port, int maxConnections, int maxRequests)
    {
        if (IsRunning) throw new InvalidOperationException("Сервер уже запущен.");
        requestLimit = maxRequests;
        connections = new SemaphoreSlim(maxConnections, maxConnections);
        cancellation = new CancellationTokenSource();
        listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        _ = AcceptClientsAsync(listener, cancellation.Token);
        WriteLog($"Сервер запущен на порту {port}.");
    }

    public void Stop()
    {
        cancellation?.Cancel();
        listener?.Stop();
        listener = null;
        connections?.Dispose();
        connections = null;
        cancellation?.Dispose();
        cancellation = null;
        WriteLog("Сервер остановлен.");
    }

    private async Task AcceptClientsAsync(TcpListener activeListener, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient client = await activeListener.AcceptTcpClientAsync(token);
                if (!connections!.Wait(0))
                {
                    _ = RejectBusyClientAsync(client);
                    continue;
                }

                _ = HandleClientAsync(client, token);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (SocketException) when (token.IsCancellationRequested) { }
        catch (Exception ex) { WriteLog($"Ошибка сервера: {ex.Message}"); }
    }

    private async Task RejectBusyClientAsync(TcpClient client)
    {
        using (client)
        using (var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
            await writer.WriteLineAsync(Protocol.Encode(new Message("BUSY", Text: "Сервер загружен. Попробуйте позже.")));
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken token)
    {
        string? username = null;
        DateTime connectedAt = DateTime.Now;
        try
        {
            using (client)
            using (var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true))
            using (var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
            {
                string? authLine = await reader.ReadLineAsync(token);
                Message? auth = authLine is null ? null : Protocol.Decode(authLine);
                if (auth?.Type != "AUTH" || auth.User is null || auth.Password is null
                    || !users.TryGetValue(auth.User, out string? password) || password != auth.Password)
                {
                    await writer.WriteLineAsync(Protocol.Encode(new Message("AUTH_FAIL", Text: "Неверное имя пользователя или пароль.")));
                    return;
                }

                username = auth.User;
                if (cooldowns.TryGetValue(username, out DateTime until) && until > DateTime.UtcNow)
                {
                    await writer.WriteLineAsync(Protocol.Encode(new Message("COOLDOWN", Text: $"Повторное подключение доступно через {Math.Ceiling((until - DateTime.UtcNow).TotalSeconds)} сек.")));
                    return;
                }

                cooldowns.TryRemove(username, out _);
                await writer.WriteLineAsync(Protocol.Encode(new Message("AUTH_OK", Text: "Подключение разрешено.")));
                WriteLog($"Подключился {username}, {connectedAt:yyyy-MM-dd HH:mm:ss}.");
                int count = 0;
                while (!token.IsCancellationRequested && await reader.ReadLineAsync(token) is { } line)
                {
                    Message? request = Protocol.Decode(line);
                    if (request?.Type == "QUIT") break;
                    if (request?.Type != "RATE") continue;
                    count++;

                    if (request.From is null || request.To is null || !Protocol.Rates.TryGetValue((request.From.ToUpperInvariant(), request.To.ToUpperInvariant()), out decimal rate))
                        await writer.WriteLineAsync(Protocol.Encode(new Message("ERROR", Text: "Эта валютная пара не поддерживается.")));
                    else
                    {
                        await writer.WriteLineAsync(Protocol.Encode(new Message("RATE_RESULT", From: request.From.ToUpperInvariant(), To: request.To.ToUpperInvariant(), Rate: rate)));
                        WriteLog($"{username}: {request.From.ToUpperInvariant()} → {request.To.ToUpperInvariant()} = {rate}.");
                    }

                    if (count >= requestLimit)
                    {
                        cooldowns[username] = DateTime.UtcNow.AddMinutes(1);
                        await writer.WriteLineAsync(Protocol.Encode(new Message("LIMIT", Text: "Лимит запросов исчерпан. Повторное подключение будет доступно через минуту.")));
                        break;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or JsonException) { }
        finally
        {
            connections?.Release();
            if (username is not null) WriteLog($"Отключился {username}, {DateTime.Now:yyyy-MM-dd HH:mm:ss}.");
        }
    }

    private void WriteLog(string text) => Log?.Invoke(text);
}
