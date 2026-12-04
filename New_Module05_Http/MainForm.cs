using System.Net;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HttpTools;

public sealed class MainForm : Form
{
    private static readonly HttpClient Http = CreateHttpClient();
    private readonly TextBox searchQuery = new() { Width = 260 };
    private readonly CheckedListBox engines = new() { Width = 160, Height = 75 };
    private readonly RichTextBox searchResults = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly FlowLayoutPanel images = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly TextBox city = new() { Width = 180 };
    private readonly TextBox weatherKey = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly TextBox weatherResult = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox movieQuery = new() { Width = 200 };
    private readonly TextBox omdbKey = new() { Width = 220, UseSystemPasswordChar = true };
    private readonly RichTextBox movieResult = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly TextBox recipient = new() { Width = 230 };
    private readonly TextBox subject = new() { Width = 230, Text = "Результат поиска фильма" };
    private readonly TextBox body = new() { Width = 350, Height = 50, Multiline = true };
    private readonly TextBox smtpHost = new() { Width = 150, Text = "smtp.gmail.com" };
    private readonly NumericUpDown smtpPort = new() { Width = 70, Minimum = 1, Maximum = 65535, Value = 587 };
    private readonly TextBox smtpUser = new() { Width = 180 };
    private readonly TextBox smtpPassword = new() { Width = 150, UseSystemPasswordChar = true };
    private string? latestMovieReport;

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120 Safari/537.36");
        return client;
    }

    public MainForm()
    {
        Text = "Модуль 5 — HTTP, SMTP"; Width = 1050; Height = 760; MinimumSize = new Size(850, 600);
        engines.Items.AddRange(["Bing", "DuckDuckGo"]); engines.SetItemChecked(0, true);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildSearchTab()); tabs.TabPages.Add(BuildWeatherTab()); tabs.TabPages.Add(BuildMovieTab());
        Controls.Add(tabs);
    }

    private TabPage BuildSearchTab()
    {
        var page = new TabPage("Поиск и изображения");
        var query = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        var web = new Button { Text = "Искать текст" }; var imageSearch = new Button { Text = "Искать изображения" };
        query.Controls.AddRange([new Label { Text = "Запрос", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, searchQuery, engines, web, imageSearch]);
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 270 };
        split.Panel1.Controls.Add(searchResults); split.Panel2.Controls.Add(images); page.Controls.Add(split); page.Controls.Add(query);
        web.Click += async (_, _) => await SearchAsync(false); imageSearch.Click += async (_, _) => await SearchAsync(true);
        return page;
    }

    private TabPage BuildWeatherTab()
    {
        var page = new TabPage("Погода"); var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        var button = new Button { Text = "Показать погоду и прогноз" };
        top.Controls.AddRange([new Label { Text = "Город", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, city,
            new Label { Text = "OpenWeatherMap API key", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, weatherKey, button]);
        page.Controls.Add(weatherResult); page.Controls.Add(top); button.Click += async (_, _) => await LoadWeatherAsync(); return page;
    }

    private TabPage BuildMovieTab()
    {
        var page = new TabPage("Фильмы и email"); var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        var find = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true }; var search = new Button { Text = "Найти фильм" };
        find.Controls.AddRange([new Label { Text = "Название", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, movieQuery,
            new Label { Text = "OMDb API key", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, omdbKey, search]);
        var mail = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true }; var send = new Button { Text = "Отправить результат вложением" };
        mail.Controls.AddRange([new Label { Text = "Кому", AutoSize = true }, recipient, new Label { Text = "Тема", AutoSize = true }, subject,
            new Label { Text = "Текст письма", AutoSize = true }, body, new Label { Text = "SMTP", AutoSize = true }, smtpHost,
            smtpPort, new Label { Text = "Логин", AutoSize = true }, smtpUser, new Label { Text = "Пароль приложения", AutoSize = true }, smtpPassword, send]);
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        layout.Controls.Add(find, 0, 0); layout.Controls.Add(movieResult, 0, 1); layout.Controls.Add(mail, 0, 2); page.Controls.Add(layout);
        search.Click += async (_, _) => await SearchMovieAsync(); send.Click += async (_, _) => await SendMovieAsync(); return page;
    }

    private async Task SearchAsync(bool imageSearch)
    {
        string q = searchQuery.Text.Trim(); if (q.Length == 0) { MessageBox.Show(this, "Введите поисковый запрос."); return; }
        try
        {
            if (imageSearch)
            {
                images.Controls.Clear(); var urls = new List<string>();
                if (engines.GetItemChecked(0)) urls.AddRange(await BingImageUrls(q));
                if (engines.GetItemChecked(1)) urls.AddRange(await DuckImageUrls(q));
                foreach (string url in urls.Distinct().Take(20)) AddImage(url);
                searchResults.Text = $"Найдено изображений: {images.Controls.Count}. Щёлкните изображение, чтобы открыть источник.";
            }
            else
            {
                var sections = new List<string>();
                if (engines.GetItemChecked(0)) sections.Add("BING\r\n" + await BingText(q));
                if (engines.GetItemChecked(1)) sections.Add("DUCKDUCKGO\r\n" + await DuckText(q));
                searchResults.Text = sections.Count == 0 ? "Выберите хотя бы одну поисковую систему." : string.Join("\r\n\r\n", sections);
            }
        }
        catch (Exception ex) { MessageBox.Show(this, $"Поиск не выполнен: {ex.Message}"); }
    }

    private static async Task<string> BingText(string q)
    {
        string html = await Http.GetStringAsync("https://www.bing.com/search?q=" + Uri.EscapeDataString(q));
        var hits = Regex.Matches(html, "<li class=\\\"b_algo\\\"[\\s\\S]*?</li>", RegexOptions.IgnoreCase).Cast<Match>().Take(10);
        return string.Join("\r\n\r\n", hits.Select(m => ExtractResult(m.Value)).Where(s => s.Length > 0));
    }

    private static async Task<string> DuckText(string q)
    {
        string html = await Http.GetStringAsync("https://html.duckduckgo.com/html/?q=" + Uri.EscapeDataString(q));
        var hits = Regex.Matches(html, "<div class=\\\"result[^>]*>[\\s\\S]*?</div>\\s*</div>", RegexOptions.IgnoreCase).Cast<Match>().Take(10);
        return string.Join("\r\n\r\n", hits.Select(m => ExtractResult(m.Value)).Where(s => s.Length > 0));
    }

    private static string ExtractResult(string html)
    {
        string text = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " "));
        return Regex.Replace(text, "\\s+", " ").Trim();
    }

    private static async Task<IEnumerable<string>> BingImageUrls(string q)
    {
        string html = await Http.GetStringAsync("https://www.bing.com/images/search?q=" + Uri.EscapeDataString(q));
        html = WebUtility.HtmlDecode(html).Replace("\\\"", "\"");
        return Regex.Matches(html, @"murl""?\s*:\s*""(?<url>https?://[^""\s]+)""", RegexOptions.IgnoreCase).Cast<Match>()
            .Select(m => m.Groups["url"].Value).Take(20);
    }

    private static async Task<IEnumerable<string>> DuckImageUrls(string q)
    {
        string html = await Http.GetStringAsync("https://duckduckgo.com/?q=" + Uri.EscapeDataString(q) + "&iax=images&ia=images");
        Match token = Regex.Match(html, @"vqd\s*=\s*['""]?(?<token>[^'""\s&]+)");
        if (!token.Success) return Array.Empty<string>();
        string json = await Http.GetStringAsync($"https://duckduckgo.com/i.js?l=us-en&o=json&q={Uri.EscapeDataString(q)}&vqd={Uri.EscapeDataString(token.Groups["token"].Value)}&f=,,,&p=1");
        using JsonDocument doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("results").EnumerateArray().Select(x => x.TryGetProperty("image", out var image) ? image.GetString() : null).Where(x => !string.IsNullOrWhiteSpace(x))!.Select(x => x!).Take(10).ToArray();
    }

    private void AddImage(string url)
    {
        try
        {
            var picture = new PictureBox { Width = 180, Height = 130, SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand };
            picture.LoadAsync(url); picture.Click += (_, _) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            images.Controls.Add(picture);
        }
        catch { }
    }

    private async Task LoadWeatherAsync()
    {
        if (string.IsNullOrWhiteSpace(city.Text) || string.IsNullOrWhiteSpace(weatherKey.Text)) { MessageBox.Show(this, "Введите город и ключ OpenWeatherMap."); return; }
        try
        {
            string key = Uri.EscapeDataString(weatherKey.Text.Trim());
            using JsonDocument geo = JsonDocument.Parse(await Http.GetStringAsync($"https://api.openweathermap.org/geo/1.0/direct?q={Uri.EscapeDataString(city.Text.Trim())}&limit=1&appid={key}"));
            if (geo.RootElement.GetArrayLength() == 0) { weatherResult.Text = "Город не найден."; return; }
            JsonElement location = geo.RootElement[0]; double lat = location.GetProperty("lat").GetDouble(), lon = location.GetProperty("lon").GetDouble();
            string place = location.GetProperty("name").GetString() ?? city.Text;
            using JsonDocument current = JsonDocument.Parse(await Http.GetStringAsync($"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&units=metric&lang=ru&appid={key}"));
            JsonElement main = current.RootElement.GetProperty("main"), weather = current.RootElement.GetProperty("weather")[0];
            var lines = new List<string> { $"Погода сейчас: {place}", $"{weather.GetProperty("description").GetString()}, {main.GetProperty("temp").GetDouble():0.#} °C",
                $"Ощущается как {main.GetProperty("feels_like").GetDouble():0.#} °C; влажность {main.GetProperty("humidity").GetInt32()}%", "", "Прогноз на 7 дней (One Call API 3.0):" };
            using JsonDocument forecast = JsonDocument.Parse(await Http.GetStringAsync($"https://api.openweathermap.org/data/3.0/onecall?lat={lat}&lon={lon}&exclude=minutely,hourly,alerts&units=metric&lang=ru&appid={key}"));
            foreach (JsonElement day in forecast.RootElement.GetProperty("daily").EnumerateArray().Take(7))
            {
                DateTime date = DateTimeOffset.FromUnixTimeSeconds(day.GetProperty("dt").GetInt64()).LocalDateTime;
                JsonElement temp = day.GetProperty("temp"), desc = day.GetProperty("weather")[0];
                lines.Add($"{date:ddd, dd.MM}: {desc.GetProperty("description").GetString()}, {temp.GetProperty("min").GetDouble():0.#}…{temp.GetProperty("max").GetDouble():0.#} °C");
            }
            weatherResult.Text = string.Join(Environment.NewLine, lines);
        }
        catch (Exception ex) { weatherResult.Text = $"Не удалось получить прогноз. Проверьте ключ и доступ к One Call API 3.0.\r\n{ex.Message}"; }
    }

    private async Task SearchMovieAsync()
    {
        if (string.IsNullOrWhiteSpace(movieQuery.Text) || string.IsNullOrWhiteSpace(omdbKey.Text)) { MessageBox.Show(this, "Введите название фильма и ключ OMDb."); return; }
        try
        {
            using JsonDocument doc = JsonDocument.Parse(await Http.GetStringAsync($"https://www.omdbapi.com/?t={Uri.EscapeDataString(movieQuery.Text.Trim())}&plot=full&apikey={Uri.EscapeDataString(omdbKey.Text.Trim())}"));
            if (doc.RootElement.TryGetProperty("Response", out var response) && response.GetString() == "False") { movieResult.Text = doc.RootElement.GetProperty("Error").GetString() ?? "Фильм не найден."; return; }
            var root = doc.RootElement;
            latestMovieReport = string.Join(Environment.NewLine, new[] { $"{Get(root, "Title")} ({Get(root, "Year")})", $"Жанр: {Get(root, "Genre")}", $"Режиссёр: {Get(root, "Director")}", $"Актёры: {Get(root, "Actors")}", $"Рейтинг IMDb: {Get(root, "imdbRating")}", $"\r\n{Get(root, "Plot")}" });
            movieResult.Text = latestMovieReport;
        }
        catch (Exception ex) { movieResult.Text = $"Ошибка поиска: {ex.Message}"; }
    }

    private static string Get(JsonElement root, string name) => root.TryGetProperty(name, out var value) ? value.GetString() ?? "—" : "—";

    private async Task SendMovieAsync()
    {
        if (latestMovieReport is null) { MessageBox.Show(this, "Сначала найдите фильм."); return; }
        try
        {
            string path = Path.Combine(Path.GetTempPath(), "movie-search-result.txt"); await File.WriteAllTextAsync(path, latestMovieReport);
            using var mail = new MailMessage(smtpUser.Text.Trim(), recipient.Text.Trim(), subject.Text, body.Text);
            mail.Attachments.Add(new Attachment(path)); using var smtp = new SmtpClient(smtpHost.Text.Trim(), (int)smtpPort.Value) { EnableSsl = true, Credentials = new NetworkCredential(smtpUser.Text.Trim(), smtpPassword.Text) };
            await smtp.SendMailAsync(mail); MessageBox.Show(this, "Письмо отправлено.");
        }
        catch (Exception ex) { MessageBox.Show(this, $"Не удалось отправить письмо: {ex.Message}"); }
    }
}
