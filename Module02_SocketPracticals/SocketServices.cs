using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Caesar.Common;
using Recipe.Common;
using CaesarRequest = Caesar.Common.Request;
using CaesarResponse = Caesar.Common.Response;
using RecipeRequest = Recipe.Common.Request;
using RecipeResponse = Recipe.Common.Response;

namespace Module02_SocketPracticals;

public sealed class CaesarService
{
    private TcpListener? listener; private CancellationTokenSource? cancel; public event Action<string>? Log;
    public void Start(int port) { listener = new TcpListener(IPAddress.Any, port); listener.Start(); cancel = new(); _ = AcceptAsync(listener, cancel.Token); Log?.Invoke($"Сервер шифра Цезаря слушает порт {port}."); }
    public void Stop() { cancel?.Cancel(); listener?.Stop(); listener = null; Log?.Invoke("Сервер шифра Цезаря остановлен."); }
    private async Task AcceptAsync(TcpListener active, CancellationToken token) { try { while (!token.IsCancellationRequested) _ = ServeAsync(await active.AcceptTcpClientAsync(token), token); } catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException) { } }
    private async Task ServeAsync(TcpClient client, CancellationToken token)
    {
        using (client) using (var read = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true)) using (var write = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
        try { while (await read.ReadLineAsync(token) is { } line) { var request = Protocol.Deserialize<CaesarRequest>(line); if (request is null || request.Exit) break; string result = CaesarCipher.Encrypt(request.Text, request.Shift); await write.WriteLineAsync(Protocol.Serialize(new CaesarResponse(result))); Log?.Invoke($"{client.Client.RemoteEndPoint}: зашифрован текст (сдвиг {request.Shift})."); } } catch (Exception ex) when (ex is IOException or OperationCanceledException) { }
    }
}

public sealed class RecipeService
{
    private readonly Dictionary<string, string> recipes = new() { ["Омлет"] = "яйца, молоко, соль", ["Блины"] = "мука, молоко, яйца, сахар", ["Салат овощной"] = "помидор, огурец, соль", ["Паста"] = "макароны, сыр, соль", ["Сырники"] = "творог, яйцо, мука, сахар" };
    private readonly ConcurrentDictionary<string, Queue<DateTime>> requests = new(); private TcpListener? listener; private CancellationTokenSource? cancel; public event Action<string>? Log;
    public void Start(int port) { listener = new TcpListener(IPAddress.Any, port); listener.Start(); cancel = new(); _ = AcceptAsync(listener, cancel.Token); Log?.Invoke($"Сервер рецептов слушает порт {port}."); }
    public void Stop() { cancel?.Cancel(); listener?.Stop(); listener = null; Log?.Invoke("Сервер рецептов остановлен."); }
    private async Task AcceptAsync(TcpListener active, CancellationToken token) { try { while (!token.IsCancellationRequested) _ = ServeAsync(await active.AcceptTcpClientAsync(token), token); } catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException) { } }
    private async Task ServeAsync(TcpClient client, CancellationToken token)
    {
        using (client) using (var read = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true)) using (var write = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
        try
        {
            string id = client.Client.RemoteEndPoint?.ToString() ?? "unknown"; var queue = requests.GetOrAdd(id, _ => new());
            while (await read.ReadLineAsync(token) is { } line)
            {
                var request = Wire.Decode<RecipeRequest>(line); if (request is null || request.Exit) break;
                string? error = null; lock (queue) { DateTime now = DateTime.UtcNow; while (queue.Count > 0 && now - queue.Peek() >= TimeSpan.FromHours(1)) queue.Dequeue(); if (queue.Count >= 10) error = "Лимит: не более 10 запросов в час."; else queue.Enqueue(now); }
                string[] found = error is null ? recipes.Where(r => request.Ingredients.All(i => r.Value.Contains(i, StringComparison.OrdinalIgnoreCase))).Select(r => $"{r.Key}: {r.Value}").ToArray() : [];
                await write.WriteLineAsync(Wire.Encode(new RecipeResponse(found, error))); Log?.Invoke($"{id}: запрос рецептов — {found.Length} результатов.");
            }
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException) { }
    }
}

public sealed class SocketClients
{
    public static async Task<string> EncryptAsync(string host, int port, string text, int shift)
    {
        using var client = new TcpClient(); await client.ConnectAsync(host, port); using var read = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true); using var write = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
        await write.WriteLineAsync(Protocol.Serialize(new CaesarRequest(text, shift))); return Protocol.Deserialize<CaesarResponse>(await read.ReadLineAsync() ?? "")?.Text ?? "Ответ сервера пуст.";
    }
    public static async Task<string[]> FindRecipesAsync(string host, int port, string[] ingredients)
    {
        using var client = new TcpClient(); await client.ConnectAsync(host, port); using var read = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true); using var write = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
        await write.WriteLineAsync(Wire.Encode(new RecipeRequest(ingredients))); var response = Wire.Decode<RecipeResponse>(await read.ReadLineAsync() ?? "");
        if (response?.Error is { } error) return [error]; return response?.Recipes ?? [];
    }
}
