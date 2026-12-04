namespace Module02_SocketPracticals;
public sealed class MainForm : Form
{
    private readonly CaesarService caesar = new(); private readonly RecipeService recipes = new();
    private readonly TextBox caesarHost = new() { Text = "127.0.0.1", Width = 140 }, recipeHost = new() { Text = "127.0.0.1", Width = 140 }, caesarInput = new() { Width = 300 }, caesarLog = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill };
    private readonly NumericUpDown shift = new() { Minimum = -10000, Maximum = 10000, Width = 80 }, caesarPort = new() { Minimum = 1, Maximum = 65535, Value = 5055, Width = 80 };
    private readonly TextBox ingredients = new() { Width = 300 }, recipeLog = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill };
    private readonly NumericUpDown recipePort = new() { Minimum = 1, Maximum = 65535, Value = 5056, Width = 80 };
    public MainForm()
    {
        Text = "Модуль 2 — оконные TCP-практические работы"; Width = 850; Height = 600;
        caesar.Log += s => Append(caesarLog, s); recipes.Log += s => Append(recipeLog, s);
        var tabs = new TabControl { Dock = DockStyle.Fill }; tabs.TabPages.Add(CaesarPage()); tabs.TabPages.Add(RecipePage()); Controls.Add(tabs);
        FormClosing += (_, _) => { caesar.Stop(); recipes.Stop(); };
    }
    private TabPage CaesarPage()
    {
        var page = new TabPage("Практическая работа 1 — Цезарь"); var panel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        panel.Controls.AddRange([new Label { Text = "Сервер", AutoSize = true }, caesarHost, new Label { Text = "Порт", AutoSize = true }, caesarPort, Button("Запустить сервер", () => Start(() => caesar.Start((int)caesarPort.Value))),
            new Label { Text = "Текст", AutoSize = true }, caesarInput, new Label { Text = "Сдвиг", AutoSize = true }, shift, Button("Зашифровать через сервер", async () => { try { Append(caesarLog, "Результат: " + await SocketClients.EncryptAsync(caesarHost.Text, (int)caesarPort.Value, caesarInput.Text, (int)shift.Value)); } catch (Exception ex) { Append(caesarLog, ex.Message); } })]);
        page.Controls.Add(caesarLog); page.Controls.Add(panel); return page;
    }
    private TabPage RecipePage()
    {
        var page = new TabPage("Практическая работа 2 — рецепты"); var panel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        panel.Controls.AddRange([new Label { Text = "Сервер", AutoSize = true }, recipeHost, new Label { Text = "Порт", AutoSize = true }, recipePort, Button("Запустить сервер", () => Start(() => recipes.Start((int)recipePort.Value))),
            new Label { Text = "Ингредиенты через запятую", AutoSize = true }, ingredients, Button("Найти рецепты", async () => { try { var result = await SocketClients.FindRecipesAsync(recipeHost.Text, (int)recipePort.Value, ingredients.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)); Append(recipeLog, result.Length == 0 ? "Подходящих рецептов нет." : string.Join(Environment.NewLine, result)); } catch (Exception ex) { Append(recipeLog, ex.Message); } })]);
        page.Controls.Add(recipeLog); page.Controls.Add(panel); return page;
    }
    private void Start(Action action) { try { action(); } catch (Exception ex) { MessageBox.Show(this, ex.Message); } }
    private static Button Button(string text, Action action) { var b = new Button { Text = text, AutoSize = true }; b.Click += (_, _) => action(); return b; }
    private void Append(TextBox box, string text) { if (IsDisposed) return; if (InvokeRequired) { try { BeginInvoke(new Action(() => Append(box, text))); } catch { } return; } box.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}"); }
}
