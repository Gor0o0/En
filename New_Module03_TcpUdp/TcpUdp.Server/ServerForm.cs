namespace TcpUdp.Server;

public partial class ServerForm : Form
{
    private readonly CurrencyServer server = new();

    public ServerForm()
    {
        InitializeComponent();
        server.Log += message => BeginInvoke(() => logBox.AppendText(message + Environment.NewLine));
    }

    private void startButton_Click(object? sender, EventArgs e)
    {
        try
        {
            server.Start((int)portInput.Value, (int)clientsInput.Value, (int)requestsInput.Value);
            startButton.Enabled = false;
            stopButton.Enabled = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось запустить сервер"); }
    }

    private void stopButton_Click(object? sender, EventArgs e)
    {
        server.Stop();
        startButton.Enabled = true;
        stopButton.Enabled = false;
    }

    private void addUserButton_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(usernameInput.Text) || string.IsNullOrWhiteSpace(passwordInput.Text))
        {
            MessageBox.Show("Введите имя пользователя и пароль.");
            return;
        }

        server.AddUser(usernameInput.Text.Trim(), passwordInput.Text);
        usersList.Items.Add(usernameInput.Text.Trim());
        usernameInput.Clear();
        passwordInput.Clear();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        server.Stop();
        base.OnFormClosing(e);
    }
}
