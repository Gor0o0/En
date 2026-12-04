namespace Chat.Server;
public sealed class ServerForm : Form
{
    private readonly ChatHub hub = new(); private readonly NumericUpDown port = new() { Minimum = 1, Maximum = 65535, Value = 5060, Width = 80 };
    private readonly ListBox users = new() { Dock = DockStyle.Fill }; private readonly TextBox log = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox censored = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox nameBox = new() { Width = 100 }; private readonly TextBox passwordBox = new() { Width = 100, UseSystemPasswordChar = true };
    private readonly TextBox badWords = new() { Width = 220, Text = "дурак,идиот" }; private readonly NumericUpDown banTime = new() { Minimum = 1, Maximum = 10080, Value = 10, Width = 65 };
    private readonly Button start = new() { Text = "Запустить сервер" };
    public ServerForm()
    {
        Text = "Модуль 4 — сервер чата"; Width = 1000; Height = 650;
        hub.Log += text => Add(log, text); hub.Censored += text => Add(censored, text);
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        top.Controls.AddRange([new Label { Text = "Порт" }, port, start, new Label { Text = "Логин" }, nameBox, new Label { Text = "Пароль" }, passwordBox,
            Button("Добавить", AddUser), Button("Удалить", DeleteUser), new Label { Text = "Бан, мин" }, banTime, Button("Бан", Ban),
            new Label { Text = "Запрещённые слова" }, badWords, Button("Применить", () => hub.SetBlockedWords(badWords.Text))]);
        var tabs = new TabControl { Dock = DockStyle.Fill }; var t1 = new TabPage("События"); t1.Controls.Add(log); var t2 = new TabPage("Цензура"); t2.Controls.Add(censored); tabs.TabPages.Add(t1); tabs.TabPages.Add(t2);
        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 700 }; split.Panel1.Controls.Add(tabs); split.Panel2.Controls.Add(users);
        Controls.Add(split); Controls.Add(top); start.Click += (_, _) => { try { hub.Start((int)port.Value); start.Enabled = false; } catch (Exception ex) { MessageBox.Show(this, ex.Message); } }; FillUsers();
    }
    private static Button Button(string text, Action action) { var b = new Button { Text = text, AutoSize = true }; b.Click += (_, _) => action(); return b; }
    private void AddUser() { try { hub.AddUser(nameBox.Text, passwordBox.Text); Add(log, $"Добавлен {nameBox.Text}"); nameBox.Clear(); passwordBox.Clear(); FillUsers(); } catch (Exception ex) { MessageBox.Show(this, ex.Message); } }
    private void DeleteUser() { if (users.SelectedItem is not string name) return; try { hub.DeleteUser(name); FillUsers(); } catch (Exception ex) { MessageBox.Show(this, ex.Message); } }
    private void Ban() { if (users.SelectedItem is string name) try { hub.BanUser(name, (int)banTime.Value); } catch (Exception ex) { MessageBox.Show(this, ex.Message); } }
    private void FillUsers() { users.Items.Clear(); foreach (string name in hub.UserNames) users.Items.Add(name); }
    private void Add(TextBox box, string text) { if (IsDisposed) return; if (InvokeRequired) { try { BeginInvoke(new Action(() => Add(box, text))); } catch { } return; } box.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}"); }
    protected override void OnFormClosing(FormClosingEventArgs e) { hub.Stop(); base.OnFormClosing(e); }
}
