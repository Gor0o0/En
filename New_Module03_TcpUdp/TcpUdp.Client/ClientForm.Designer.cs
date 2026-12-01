#nullable enable
namespace TcpUdp.Client;

partial class ClientForm
{
    private System.ComponentModel.IContainer? components;
    private TextBox hostInput = null!, userInput = null!, passwordInput = null!, fromInput = null!, toInput = null!, outputBox = null!;
    private NumericUpDown portInput = null!;
    private Button connectButton = null!, disconnectButton = null!, requestButton = null!;

    protected override void Dispose(bool disposing) { if (disposing) components?.Dispose(); base.Dispose(disposing); }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        Text = "TCP-клиент — курс валют"; ClientSize = new Size(720, 520); MinimumSize = new Size(620, 450);
        Controls.Add(new Label { Text = "Сервер", Left = 18, Top = 22, AutoSize = true });
        hostInput = new TextBox { Left = 78, Top = 18, Width = 180, Text = "127.0.0.1" }; Controls.Add(hostInput);
        Controls.Add(new Label { Text = "Порт", Left = 272, Top = 22, AutoSize = true });
        portInput = new NumericUpDown { Left = 315, Top = 18, Width = 85, Minimum = 1, Maximum = 65535, Value = 5050 }; Controls.Add(portInput);
        userInput = new TextBox { Left = 18, Top = 58, Width = 155, PlaceholderText = "Имя пользователя" }; Controls.Add(userInput);
        passwordInput = new TextBox { Left = 183, Top = 58, Width = 155, PlaceholderText = "Пароль", UseSystemPasswordChar = true }; Controls.Add(passwordInput);
        connectButton = new Button { Text = "Подключиться", Left = 350, Top = 56, Width = 120, Height = 30 };
        connectButton.Click += connectButton_Click; Controls.Add(connectButton);
        disconnectButton = new Button { Text = "Отключиться", Left = 480, Top = 56, Width = 120, Height = 30, Enabled = false };
        disconnectButton.Click += disconnectButton_Click; Controls.Add(disconnectButton);
        fromInput = new TextBox { Left = 18, Top = 112, Width = 100, Text = "USD" }; Controls.Add(fromInput);
        Controls.Add(new Label { Text = "→", Left = 128, Top = 116, AutoSize = true });
        toInput = new TextBox { Left = 155, Top = 112, Width = 100, Text = "EUR" }; Controls.Add(toInput);
        requestButton = new Button { Text = "Запросить курс", Left = 270, Top = 108, Width = 135, Height = 30, Enabled = false };
        requestButton.Click += requestButton_Click; Controls.Add(requestButton);
        outputBox = new TextBox { Left = 18, Top = 158, Width = 660, Height = 310, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        Controls.Add(outputBox);
    }
}
