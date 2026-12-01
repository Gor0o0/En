using System.Security.Cryptography;
using System.Text;

namespace Module05_ParallelProgramming;

public partial class Form1 : Form
{
    private CancellationTokenSource? analysisCancellation;

    public Form1()
    {
        InitializeComponent();
    }

    private async void analyzeButton_Click(object? sender, EventArgs e)
    {
        analysisCancellation?.Cancel();
        analysisCancellation?.Dispose();
        analysisCancellation = new CancellationTokenSource();
        CancellationToken token = analysisCancellation.Token;

        string text = inputText.Text;
        bool sentences = sentencesOption.Checked;
        bool characters = charactersOption.Checked;
        bool words = wordsOption.Checked;
        bool questions = questionsOption.Checked;
        bool exclamations = exclamationsOption.Checked;
        analyzeButton.Enabled = false;
        analysisOutput.Clear();

        try
        {
            string report = await Task.Run(
                () => AnalyzeText(text, sentences, characters, words, questions, exclamations, token),
                token);
            token.ThrowIfCancellationRequested();

            if (fileOption.Checked)
            {
                analysisOutput.Text = "Анализ завершён. Нажмите «Сохранить отчёт...», чтобы выбрать файл.";
                analysisOutput.Tag = report;
            }
            else
            {
                analysisOutput.Text = report;
                analysisOutput.Tag = null;
            }
        }
        catch (OperationCanceledException)
        {
            analysisOutput.Text = "Анализ остановлен.";
        }
        finally
        {
            analyzeButton.Enabled = true;
        }
    }

    private static string AnalyzeText(
        string text,
        bool includeSentences,
        bool includeCharacters,
        bool includeWords,
        bool includeQuestions,
        bool includeExclamations,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string[] parts = text.Split(new[] { '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);
        int sentenceCount = parts.Count(part => !string.IsNullOrWhiteSpace(part));
        int questionCount = text.Count(character => character == '?');
        int exclamationCount = text.Count(character => character == '!');
        int wordCount = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        cancellationToken.ThrowIfCancellationRequested();

        var report = new StringBuilder("Отчёт по анализу текста");
        if (includeSentences) report.AppendLine().Append($"Предложений: {sentenceCount}");
        if (includeCharacters) report.AppendLine().Append($"Символов: {text.Length}");
        if (includeWords) report.AppendLine().Append($"Слов: {wordCount}");
        if (includeQuestions) report.AppendLine().Append($"Вопросительных предложений: {questionCount}");
        if (includeExclamations) report.AppendLine().Append($"Восклицательных предложений: {exclamationCount}");
        return report.ToString();
    }

    private void stopButton_Click(object? sender, EventArgs e)
    {
        analysisCancellation?.Cancel();
    }

    private void saveReportButton_Click(object? sender, EventArgs e)
    {
        if (analysisOutput.Tag is not string report)
        {
            MessageBox.Show("Сначала выполните анализ в режиме сохранения в файл.", "Отчёт");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Текстовый файл (*.txt)|*.txt|Все файлы (*.*)|*.*",
            FileName = "Отчёт.txt"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(dialog.FileName, report, Encoding.UTF8);
            analysisOutput.Text = $"Отчёт сохранён: {dialog.FileName}";
        }
    }

    private void sourceBrowseButton_Click(object? sender, EventArgs e)
    {
        BrowseForFolder(sourcePath);
    }

    private void destinationBrowseButton_Click(object? sender, EventArgs e)
    {
        BrowseForFolder(destinationPath);
    }

    private static void BrowseForFolder(TextBox target)
    {
        using var dialog = new FolderBrowserDialog();
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            target.Text = dialog.SelectedPath;
        }
    }

    private async void moveButton_Click(object? sender, EventArgs e)
    {
        string source = sourcePath.Text.Trim();
        string destination = destinationPath.Text.Trim();
        if (!Directory.Exists(source) || string.IsNullOrWhiteSpace(destination))
        {
            MessageBox.Show("Укажите существующую исходную папку и папку-приёмник.", "Проверка данных");
            return;
        }

        moveButton.Enabled = false;
        fileReport.Clear();

        try
        {
            string report = await Task.Run(() => MoveOriginalFiles(source, destination));
            fileReport.Text = report;
        }
        catch (Exception exception)
        {
            fileReport.Text = $"Операция завершилась с ошибкой: {exception.Message}";
        }
        finally
        {
            moveButton.Enabled = true;
        }
    }

    private static string MoveOriginalFiles(string source, string destination)
    {
        string sourceFullPath = Path.GetFullPath(source);
        string destinationFullPath = Path.GetFullPath(destination);
        if (destinationFullPath.StartsWith(sourceFullPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || string.Equals(sourceFullPath, destinationFullPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Папка-приёмник не должна находиться внутри исходной папки.");
        }

        Directory.CreateDirectory(destinationFullPath);
        string[] files = Directory.GetFiles(sourceFullPath, "*", SearchOption.AllDirectories);
        var knownHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var log = new StringBuilder("Отчёт о переносе файлов");
        int moved = 0;
        int duplicates = 0;

        foreach (string file in files)
        {
            string hash;
            using (var stream = File.OpenRead(file))
            {
                hash = Convert.ToHexString(SHA256.HashData(stream));
            }

            if (!knownHashes.Add(hash))
            {
                duplicates++;
                log.AppendLine().Append($"Дубликат оставлен в источнике: {file}");
                continue;
            }

            string target = Path.Combine(destinationFullPath, Path.GetFileName(file));
            target = FindAvailablePath(target);
            File.Move(file, target);
            moved++;
            log.AppendLine().Append($"Перенесён оригинал: {file} → {target}");
        }

        log.AppendLine().AppendLine().Append($"Перенесено оригиналов: {moved}");
        log.Append($"Найдено дубликатов: {duplicates}");
        return log.ToString();
    }

    private static string FindAvailablePath(string path)
    {
        if (!File.Exists(path)) return path;

        string directory = Path.GetDirectoryName(path)!;
        string name = Path.GetFileNameWithoutExtension(path);
        string extension = Path.GetExtension(path);
        int index = 1;

        string candidate;
        do
        {
            candidate = Path.Combine(directory, $"{name} ({index++}){extension}");
        }
        while (File.Exists(candidate));

        return candidate;
    }
}
