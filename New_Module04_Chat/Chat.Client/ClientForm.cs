using Chat.Shared;
namespace Chat.Client;
public sealed class ClientForm : Form
{
    private readonly TextBox host = new() { Text = "127.0.0.1", Width = 110 }, user = new() { Width = 100 }, password = new() { Width = 100, UseSystemPasswordChar = true };
    private readonly NumericUpDown port = new() { Minimum = 1, Maximum = 65535, Value = 5060, Width = 65 }; private readonly Button login = new() { Text = "Войти" }, register = new() { Text = "Регистрация" };
    private readonly TextBox room = new() { Width = 100 }, to = new() { Width = 100 }, message = new() { Dock = DockStyle.Fill };
    private readonly TextBox transcript = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical }; private ChatConnection? connection;
    public ClientForm()
    {
        Text = "Модуль 4 — клиент чата"; Width = 800; Height = 600;
        var auth = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5) }; auth.Controls.AddRange([new Label { Text = "Сервер" }, host, new Label { Text = "Порт" }, port, new Label { Text = "Логин" }, user, new Label { Text = "Пароль" }, password, login, register]);
        var modes = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5) }; var join = new Button { Text = "Войти в комнату" }; var global = new Button { Text = "Общий чат" };
        modes.Controls.AddRange([new Label { Text = "Комната" }, room, join, new Label { Text = "Личное сообщение кому" }, to, global]);
        var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 42, ColumnCount = 2 }; bottom.ColumnStyles.Add(new(SizeType.Percent, 100)); bottom.ColumnStyles.Add(new(SizeType.Absolute, 100)); bottom.Controls.Add(message); var send = new Button { Text = "Отправить" }; bottom.Controls.Add(send, 1, 0);
        Controls.Add(transcript); Controls.Add(bottom); Controls.Add(modes); Controls.Add(auth);
        login.Click += async (_, _) => await LoginAsync(); register.Click += async (_, _) => await LoginAsync(true); join.Click += async (_, _) => await SendPacket(new("JOIN", Room: room.Text.Trim())); global.Click += async (_, _) => await SendPacket(new("JOIN")); send.Click += async (_, _) => { var text = message.Text.Trim(); message.Clear(); if (text.Length > 0) await SendPacket(new("MESSAGE", To: string.IsNullOrWhiteSpace(to.Text) ? null : to.Text.Trim(), Text: text)); };
        FormClosing += async (_, _) => { if (connection is not null) await connection.DisposeAsync(); };
    }
    private async Task LoginAsync(bool registering = false)
    {
        try { if (connection is not null) { await connection.DisposeAsync(); connection = null; login.Text = "Войти"; return; }
            connection = new(); connection.Received += OnPacket; var result = await connection.ConnectAsync(host.Text.Trim(), (int)port.Value, user.Text.Trim(), password.Text, registering);
            if (result.Type != "AUTH_OK") { Add(result.Text ?? "Вход не выполнен."); await connection.DisposeAsync(); connection = null; } else { login.Text = "Выйти"; Add("Вы вошли в чат." + (result.IsAdmin ? " Администратор." : "")); }
        } catch (Exception ex) { Add(ex.Message); if (connection is not null) await connection.DisposeAsync(); connection = null; }
    }
    private async Task SendPacket(Packet p) { if (connection is null) { Add("Сначала войдите на сервер."); return; } try { await connection.SendAsync(p); } catch (Exception ex) { Add(ex.Message); } }
    private void OnPacket(Packet p) => Add(p.Type == "MESSAGE" ? $"{p.From}{(p.To is null ? "" : " → " + p.To)}: {p.Text}" : p.Text ?? p.Type);
    private void Add(string text) { if (IsDisposed) return; if (InvokeRequired) { try { BeginInvoke(new Action(() => Add(text))); } catch { } return; } transcript.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}"); }
}
