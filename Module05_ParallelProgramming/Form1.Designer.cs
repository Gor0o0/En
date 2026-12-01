#nullable enable

namespace Module05_ParallelProgramming;

partial class Form1
{
    private System.ComponentModel.IContainer? components;
    private TabControl tabs = null!;
    private TextBox inputText = null!, analysisOutput = null!;
    private Button analyzeButton = null!, stopButton = null!, saveReportButton = null!;
    private CheckBox sentencesOption = null!, charactersOption = null!, wordsOption = null!;
    private CheckBox questionsOption = null!, exclamationsOption = null!;
    private RadioButton screenOption = null!, fileOption = null!;
    private TextBox sourcePath = null!, destinationPath = null!, fileReport = null!;
    private Button sourceBrowseButton = null!, destinationBrowseButton = null!, moveButton = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        Text = "Модуль 5 — Параллельное программирование";
        ClientSize = new Size(920, 680);
        MinimumSize = new Size(800, 600);

        tabs = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(tabs);

        var textTab = new TabPage("Анализ текста");
        var filesTab = new TabPage("Файлы и дубликаты");
        tabs.TabPages.AddRange(new[] { textTab, filesTab });
        BuildTextTab(textTab);
        BuildFilesTab(filesTab);
    }

    private void BuildTextTab(TabPage page)
    {
        page.Controls.Add(new Label { Text = "Текст для анализа:", Left = 18, Top = 14, AutoSize = true });
        inputText = new TextBox
        {
            Left = 18,
            Top = 38,
            Width = 850,
            Height = 190,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        page.Controls.Add(inputText);

        page.Controls.Add(new Label { Text = "Что включить в отчёт:", Left = 18, Top = 244, AutoSize = true });
        sentencesOption = AddCheckBox(page, "Предложения", 18, 270, true);
        charactersOption = AddCheckBox(page, "Символы", 145, 270, true);
        wordsOption = AddCheckBox(page, "Слова", 250, 270, true);
        questionsOption = AddCheckBox(page, "Вопросительные предложения", 340, 270, true);
        exclamationsOption = AddCheckBox(page, "Восклицательные предложения", 540, 270, true);

        screenOption = new RadioButton { Text = "Показать на экране", Left = 18, Top = 305, Width = 160, Checked = true };
        fileOption = new RadioButton { Text = "Сохранить в файл", Left = 190, Top = 305, Width = 150 };
        page.Controls.AddRange(new Control[] { screenOption, fileOption });

        analyzeButton = AddButton(page, "Начать анализ", 18, 340, 130);
        stopButton = AddButton(page, "Остановить", 158, 340, 110);
        saveReportButton = AddButton(page, "Сохранить отчёт...", 278, 340, 150);
        analysisOutput = new TextBox
        {
            Left = 18,
            Top = 385,
            Width = 850,
            Height = 220,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        page.Controls.Add(analysisOutput);

        analyzeButton.Click += analyzeButton_Click;
        stopButton.Click += stopButton_Click;
        saveReportButton.Click += saveReportButton_Click;
    }

    private void BuildFilesTab(TabPage page)
    {
        page.Controls.Add(new Label { Text = "Исходная папка:", Left = 18, Top = 20, AutoSize = true });
        sourcePath = AddPathBox(page, 18, 45);
        sourceBrowseButton = AddButton(page, "Обзор...", 700, 43, 110);
        sourceBrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        page.Controls.Add(new Label { Text = "Папка-приёмник:", Left = 18, Top = 90, AutoSize = true });
        destinationPath = AddPathBox(page, 18, 115);
        destinationBrowseButton = AddButton(page, "Обзор...", 700, 113, 110);
        destinationBrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        moveButton = AddButton(page, "Проверить и перенести оригиналы", 18, 158, 260);
        fileReport = new TextBox
        {
            Left = 18,
            Top = 205,
            Width = 850,
            Height = 390,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        page.Controls.Add(fileReport);

        sourceBrowseButton.Click += sourceBrowseButton_Click;
        destinationBrowseButton.Click += destinationBrowseButton_Click;
        moveButton.Click += moveButton_Click;
    }

    private static CheckBox AddCheckBox(Control parent, string text, int left, int top, bool selected)
    {
        var checkBox = new CheckBox { Text = text, Left = left, Top = top, AutoSize = true, Checked = selected };
        parent.Controls.Add(checkBox);
        return checkBox;
    }

    private static Button AddButton(Control parent, string text, int left, int top, int width)
    {
        var button = new Button { Text = text, Left = left, Top = top, Width = width, Height = 32 };
        parent.Controls.Add(button);
        return button;
    }

    private static TextBox AddPathBox(Control parent, int left, int top)
    {
        var textBox = new TextBox
        {
            Left = left,
            Top = top,
            Width = 660,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        parent.Controls.Add(textBox);
        return textBox;
    }
}
