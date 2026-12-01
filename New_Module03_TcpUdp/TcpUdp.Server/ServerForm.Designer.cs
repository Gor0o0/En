#nullable enable
namespace TcpUdp.Server;

partial class ServerForm
{
    private System.ComponentModel.IContainer? components;
    private NumericUpDown portInput = null!, clientsInput = null!, requestsInput = null!;
    private TextBox usernameInput = null!, passwordInput = null!, logBox = null!;
    private ListBox usersList = null!;
    private Button startButton = null!, stopButton = null!, addUserButton = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        Text = "TCP-сервер — курс валют"; ClientSize = new Size(900, 620); MinimumSize = new Size(760, 520);
        Controls.Add(new Label { Text = "Порт", Left = 18, Top = 22, AutoSize = true });
        portInput = new NumericUpDown { Left = 65, Top = 18, Width = 90, Minimum = 1, Maximum = 65535, Value = 5050 };
        Controls.Add(portInput);
        Controls.Add(new Label { Text = "Подключений", Left = 175, Top = 22, AutoSize = true });
        clientsInput = new NumericUpDown { Left = 275, Top = 18, Width = 70, Minimum = 1, Maximum = 1000, Value = 20 };
        Controls.Add(clientsInput);
        Controls.Add(new Label { Text = "Запросов за сессию", Left = 365, Top = 22, AutoSize = true });
        requestsInput = new NumericUpDown { Left = 490, Top = 18, Width = 70, Minimum = 1, Maximum = 10000, Value = 10 };
        Controls.Add(requestsInput);
        startButton = new Button { Text = "Запустить сервер", Left = 580, Top = 16, Width = 130, Height = 30 };
        startButton.Click += startButton_Click; Controls.Add(startButton);
        stopButton = new Button { Text = "Остановить", Left = 720, Top = 16, Width = 120, Height = 30, Enabled = false };
        stopButton.Click += stopButton_Click; Controls.Add(stopButton);

        Controls.Add(new Label { Text = "Добавление учётной записи", Left = 18, Top = 68, AutoSize = true });
        usernameInput = new TextBox { Left = 18, Top = 92, Width = 170, PlaceholderText = "Имя пользователя" };
        Controls.Add(usernameInput);
        passwordInput = new TextBox { Left = 198, Top = 92, Width = 170, PlaceholderText = "Пароль", UseSystemPasswordChar = true };
        Controls.Add(passwordInput);
        addUserButton = new Button { Text = "Добавить / обновить", Left = 378, Top = 90, Width = 160, Height = 30 };
        addUserButton.Click += addUserButton_Click; Controls.Add(addUserButton);
        usersList = new ListBox { Left = 555, Top = 72, Width = 285, Height = 100, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        Controls.Add(usersList);
        Controls.Add(new Label { Text = "Журнал подключений и запросов", Left = 18, Top = 190, AutoSize = true });
        logBox = new TextBox { Left = 18, Top = 216, Width = 822, Height = 350, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        Controls.Add(logBox);
    }
}
