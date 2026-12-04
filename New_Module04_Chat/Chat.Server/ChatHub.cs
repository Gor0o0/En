using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Chat.Shared;

namespace Chat.Server;

internal sealed class ChatHub
{
    private sealed record UserRecord(string Hash, bool Admin = false);
    private sealed class Peer(string name, StreamWriter writer, TcpClient client)
    {
        public string Name { get; } = name; public StreamWriter Writer { get; } = writer; public string? Room { get; set; }
        public TcpClient Client { get; } = client;
        public readonly SemaphoreSlim SendLock = new(1, 1);
    }
    private readonly ConcurrentDictionary<string, Peer> peers = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, DateTime> bans = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, UserRecord> users = new(StringComparer.OrdinalIgnoreCase);
    private readonly object usersLock = new();
    private readonly string usersFile = Path.Combine(AppContext.BaseDirectory, "chat-users.json");
    private TcpListener? listener; private CancellationTokenSource? cancel;
    private string[] blockedWords = ["дурак", "идиот"];
    public event Action<string>? Log; public event Action<string>? Censored;
    public bool Running => listener is not null;

    public ChatHub()
    {
        if (File.Exists(usersFile))
            try { users = JsonSerializer.Deserialize<Dictionary<string, UserRecord>>(File.ReadAllText(usersFile)) ?? new(StringComparer.OrdinalIgnoreCase); }
            catch { users = new(StringComparer.OrdinalIgnoreCase); }
        if (!users.ContainsKey("admin")) { users["admin"] = new(Wire.HashPassword("admin123"), true); SaveUsers(); }
    }

    public IReadOnlyCollection<string> UserNames { get { lock (usersLock) return users.Keys.ToArray(); } }
    public void AddUser(string name, string password)
    {
        name = name.Trim(); if (name.Length == 0 || password.Length < 4) throw new ArgumentException("Укажите логин и пароль от 4 символов.");
        lock (usersLock) { if (users.ContainsKey(name)) throw new InvalidOperationException("Логин уже занят."); users[name] = new(Wire.HashPassword(password)); SaveUsers(); }
    }
    public void DeleteUser(string name)
    {
        if (name.Equals("admin", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Удалить встроенную учётную запись администратора нельзя.");
        lock (usersLock) { if (!users.Remove(name)) throw new InvalidOperationException("Пользователь не найден."); SaveUsers(); }
        if (peers.TryRemove(name, out var peer)) peer.Client.Dispose(); Log?.Invoke($"Пользователь {name} удалён.");
    }
    public void BanUser(string name, int minutes)
    {
        if (minutes < 1) throw new ArgumentOutOfRangeException(nameof(minutes));
        bans[name] = DateTime.UtcNow.AddMinutes(minutes);
        if (peers.TryRemove(name, out var peer)) peer.Client.Dispose(); Log?.Invoke($"Пользователь {name} заблокирован на {minutes} мин.");
    }
    public void SetBlockedWords(string text) => blockedWords = text.Split([',', ';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(w => w.Length > 0).ToArray();

    public void Start(int port)
    {
        if (Running) throw new InvalidOperationException("Сервер уже запущен.");
        listener = new TcpListener(IPAddress.Any, port); listener.Start(); cancel = new(); _ = AcceptAsync(listener, cancel.Token); Log?.Invoke($"Чат запущен на порту {port}.");
    }
    public void Stop()
    {
        cancel?.Cancel(); listener?.Stop(); listener = null; cancel?.Dispose(); cancel = null;
        foreach (var peer in peers.Values) peer.Client.Dispose(); peers.Clear(); Log?.Invoke("Сервер остановлен.");
    }
    private async Task AcceptAsync(TcpListener active, CancellationToken token)
    {
        try { while (!token.IsCancellationRequested) _ = HandleAsync(await active.AcceptTcpClientAsync(token), token); }
        catch (OperationCanceledException) { } catch (SocketException) when (token.IsCancellationRequested) { } catch (ObjectDisposedException) { }
    }
    private async Task HandleAsync(TcpClient client, CancellationToken token)
    {
        string? name = null; Peer? peer = null;
        using (client)
        using (var input = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true))
        using (var output = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
        {
            try
            {
                string? authLine = await input.ReadLineAsync(token); Packet? auth = authLine is null ? null : Wire.Decode(authLine);
                if (auth?.Type != "AUTH" || auth.User is null || auth.Password is null) { await output.WriteLineAsync(Wire.Encode(new("ERROR", Text: "Требуется авторизация."))); return; }
                if (bans.TryGetValue(auth.User, out DateTime until) && until > DateTime.UtcNow) { await output.WriteLineAsync(Wire.Encode(new("ERROR", Text: $"Блокировка до {until.ToLocalTime():HH:mm:ss}."))); return; }
                UserRecord? record; string? registrationError = null;
                lock (usersLock)
                {
                    if (auth.Type == "REGISTER")
                    {
                        if (auth.Password.Length < 4 || users.ContainsKey(auth.User)) registrationError = "Логин занят или пароль короче 4 символов.";
                        else { users[auth.User] = new(Wire.HashPassword(auth.Password)); SaveUsers(); Log?.Invoke($"Зарегистрирован пользователь {auth.User}."); }
                    }
                    users.TryGetValue(auth.User, out record);
                }
                if (registrationError is not null) { await output.WriteLineAsync(Wire.Encode(new("ERROR", Text: registrationError))); return; }
                if (record is null || record.Hash != Wire.HashPassword(auth.Password)) { await output.WriteLineAsync(Wire.Encode(new("ERROR", Text: "Неверный логин или пароль."))); return; }
                name = auth.User; peer = new(name, output, client);
                if (!peers.TryAdd(name, peer)) { await output.WriteLineAsync(Wire.Encode(new("ERROR", Text: "Пользователь уже подключён."))); return; }
                await output.WriteLineAsync(Wire.Encode(new("AUTH_OK", User: name, IsAdmin: record.Admin)));
                Log?.Invoke($"Подключился {name} ({client.Client.RemoteEndPoint}).");
                while (await input.ReadLineAsync(token) is { } line)
                {
                    Packet? packet = Wire.Decode(line); if (packet is null) continue;
                    if (packet.Type == "JOIN") { peer.Room = string.IsNullOrWhiteSpace(packet.Room) ? null : packet.Room.Trim(); await SendAsync(peer, new("INFO", Text: peer.Room is null ? "Общий чат" : $"Вы в комнате {peer.Room}")); continue; }
                    if (packet.Type != "MESSAGE" || string.IsNullOrWhiteSpace(packet.Text)) continue;
                    string safeText = packet.Text;
                    foreach (string word in blockedWords) if (word.Length > 0 && safeText.Contains(word, StringComparison.OrdinalIgnoreCase)) { safeText = ReplaceIgnoreCase(safeText, word, "###"); Censored?.Invoke($"{name}: отправил сообщение с запрещённым словом."); }
                    var message = new Packet("MESSAGE", From: name, To: packet.To, Room: peer.Room, Text: safeText);
                    if (!string.IsNullOrWhiteSpace(packet.To))
                    {
                        if (peers.TryGetValue(packet.To, out var target)) { await SendAsync(target, message); await SendAsync(peer, message); }
                        else await SendAsync(peer, new("ERROR", Text: "Получатель не в сети."));
                    }
                    else if (peer.Room is null) await BroadcastAsync(message, null);
                    else await BroadcastAsync(message, peer.Room);
                }
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or SocketException or JsonException or ObjectDisposedException) { }
            finally { if (name is not null) { if (peers.TryGetValue(name, out var current) && ReferenceEquals(current, peer)) peers.TryRemove(name, out _); Log?.Invoke($"Отключился {name}."); } }
        }
    }
    private async Task BroadcastAsync(Packet packet, string? room)
    {
        foreach (Peer target in peers.Values.Where(p => room is null ? p.Room is null : p.Room == room)) await SendAsync(target, packet);
    }
    private static async Task SendAsync(Peer peer, Packet packet)
    {
        await peer.SendLock.WaitAsync(); try { await peer.Writer.WriteLineAsync(Wire.Encode(packet)); } catch (IOException) { } finally { peer.SendLock.Release(); }
    }
    private void SaveUsers() => File.WriteAllText(usersFile, JsonSerializer.Serialize(users, new JsonSerializerOptions { WriteIndented = true }));
    private static string ReplaceIgnoreCase(string source, string word, string replacement) => System.Text.RegularExpressions.Regex.Replace(source, System.Text.RegularExpressions.Regex.Escape(word), replacement, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
}
