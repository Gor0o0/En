using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Module02_SocketChat;

public sealed class MainForm : Form
{
    private readonly TextBox host = new() { Text = "127.0.0.1", Width = 130 };
    private readonly NumericUpDown port = new() { Minimum = 1, Maximum = 65535, Value = 5057, Width = 90 };
    private readonly TextBox login = new() { Text = Environment.UserName, Width = 120 };
    private readonly ComboBox clientMode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly ComboBox serverMode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly TextBox transcript = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
    private readonly TextBox message = new() { Dock = DockStyle.Fill };
    private readonly Button connect = new() { Text = "Подключиться" };
    private readonly Button startServer = new() { Text = "Запустить сервер" };
    private TcpListener? listener;
    private TcpClient? client;
    private StreamReader? reader;
    private StreamWriter? writer;
    private StreamWriter? activeServerWriter;
    private CancellationTokenSource? lifetime;
    private static readonly string[] Replies = ["Понятно.", "Интересная мысль!", "Согласен.", "Расскажите подробнее.", "Спасибо за сообщение."];

    public MainForm()
    {
        Text = "Модуль 2 — TCP-чат"; Width = 850; Height = 600; MinimumSize = new Size(650, 420);
        clientMode.Items.AddRange(["Человек-клиент", "Компьютер-клиент"]); clientMode.SelectedIndex = 0;
        serverMode.Items.AddRange(["Человек-сервер", "Компьютер-сервер"]); serverMode.SelectedIndex = 0;
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        top.Controls.AddRange([new Label { Text = "IP", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, host,
            new Label { Text = "Порт", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, port,
            new Label { Text = "Логин", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, login,
            new Label { Text = "Клиент", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, clientMode, connect,
            new Label { Text = "Сервер", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, serverMode, startServer]);
        var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 44, ColumnCount = 2 };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        bottom.Controls.Add(message, 0, 0); var send = new Button { Text = "Отправить" }; bottom.Controls.Add(send, 1, 0);
        Controls.Add(transcript); Controls.Add(bottom); Controls.Add(top);
        connect.Click += async (_, _) => await ConnectAsync(); startServer.Click += (_, _) => StartServer(); send.Click += async (_, _) => await SendAsync();
        message.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SendAsync(); } };
        FormClosing += async (_, _) => { lifetime?.Cancel(); listener?.Stop(); await DisconnectAsync(); };
    }

    private void StartServer()
    {
        try
        {
            listener = new TcpListener(IPAddress.Any, (int)port.Value); listener.Start();
            lifetime = new CancellationTokenSource(); startServer.Enabled = false; Log($"Сервер слушает порт {port.Value}.");
            _ = AcceptAsync(listener, lifetime.Token);
        }
        catch (Exception ex) { Log($"Не удалось запустить сервер: {ex.Message}"); }
    }

    private async Task AcceptAsync(TcpListener active, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var accepted = await active.AcceptTcpClientAsync(token);
                _ = HandlePeerAsync(accepted, token);
            }
        }
        catch (OperationCanceledException) { } catch (SocketException) when (token.IsCancellationRequested) { }
        catch (ObjectDisposedException) { }
    }

    private async Task HandlePeerAsync(TcpClient peer, CancellationToken token)
    {
        string peerName = peer.Client.RemoteEndPoint?.ToString() ?? "клиент";
        using (peer)
        using (var input = new StreamReader(peer.GetStream(), Encoding.UTF8, leaveOpen: true))
        using (var output = new StreamWriter(peer.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
        {
            Log($"Подключился {peerName}.");
            try
            {
                await output.WriteLineAsync("Введите логин:");
                string? name = await input.ReadLineAsync(token); if (name is null) return;
                Log($"{name} вошёл в чат.");
                activeServerWriter = output;
                while (await input.ReadLineAsync(token) is { } line)
                {
                    Log($"{name}: {line}");
                    if (line.Equals("Bye", StringComparison.OrdinalIgnoreCase)) { await output.WriteLineAsync("Bye"); break; }
                    if (serverMode.SelectedIndex == 1) await output.WriteLineAsync(Replies[Random.Shared.Next(Replies.Length)]);
                    else Log("Введите ответ в поле сообщения и нажмите «Отправить».");
                }
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException) { }
            if (ReferenceEquals(activeServerWriter, output)) activeServerWriter = null;
            Log($"Отключился {peerName}.");
        }
    }

    private async Task ConnectAsync()
    {
        if (client is not null) { await DisconnectAsync(); return; }
        try
        {
            client = new TcpClient(); await client.ConnectAsync(host.Text.Trim(), (int)port.Value);
            reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
            writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
            await writer.WriteLineAsync(login.Text.Trim());
            connect.Text = "Отключиться"; Log($"Подключено к {host.Text}:{port.Value}.");
            _ = ReadPeerAsync();
            if (clientMode.SelectedIndex == 1) _ = AutoTalkAsync();
            else message.Focus();
        }
        catch (Exception ex) { client?.Dispose(); client = null; Log($"Ошибка подключения: {ex.Message}"); }
    }

    private async Task ReadPeerAsync()
    {
        try
        {
            while (reader is not null && await reader.ReadLineAsync() is { } line)
            {
                Log($"Сервер: {line}"); if (line.Equals("Bye", StringComparison.OrdinalIgnoreCase)) break;
            }
        }
        catch (IOException) { }
        finally { if (!IsDisposed) BeginInvoke(new Action(async () => await DisconnectAsync())); }
    }

    private async Task AutoTalkAsync()
    {
        while (client is not null)
        {
            await Task.Delay(TimeSpan.FromSeconds(4));
            if (client is null) break;
            await SendLineAsync("Здравствуйте! Как ваши дела?");
        }
    }

    private async Task SendAsync()
    {
        string text = message.Text.Trim(); if (text.Length == 0) return;
        message.Clear();
        if (client is not null) await SendLineAsync(text);
        else if (listener is not null && activeServerWriter is not null)
        {
            try { await activeServerWriter.WriteLineAsync(text); Log($"Сервер: {text}"); }
            catch (IOException ex) { Log($"Не удалось отправить ответ: {ex.Message}"); }
        }
        else Log("Сначала запустите сервер или подключитесь к нему.");
    }

    private async Task SendLineAsync(string text)
    {
        if (writer is null) return;
        try { await writer.WriteLineAsync(text); Log($"{login.Text}: {text}"); if (text.Equals("Bye", StringComparison.OrdinalIgnoreCase)) await DisconnectAsync(); }
        catch (IOException ex) { Log($"Ошибка отправки: {ex.Message}"); await DisconnectAsync(); }
    }

    private Task DisconnectAsync()
    {
        client?.Dispose(); client = null; reader?.Dispose(); reader = null; writer?.Dispose(); writer = null;
        connect.Text = "Подключиться"; return Task.CompletedTask;
    }

    private void Log(string text)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { try { BeginInvoke(new Action(() => Log(text))); } catch (InvalidOperationException) { } return; }
        transcript.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
    }
}
