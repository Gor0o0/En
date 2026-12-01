using TcpUdp.Shared;
using Message = TcpUdp.Shared.Message;

namespace TcpUdp.Client;

public partial class ClientForm : Form
{
    private readonly CurrencyClient client = new();
    private bool connected;

    public ClientForm() => InitializeComponent();

    private async void connectButton_Click(object? sender, EventArgs e)
    {
        try
        {
            string status = await client.ConnectAsync(hostInput.Text.Trim(), (int)portInput.Value, userInput.Text, passwordInput.Text);
            connected = true; connectButton.Enabled = false; disconnectButton.Enabled = true; requestButton.Enabled = true;
            outputBox.AppendText(status + Environment.NewLine);
        }
        catch (Exception ex) { outputBox.AppendText($"Подключение не выполнено: {ex.Message}{Environment.NewLine}"); }
    }

    private async void requestButton_Click(object? sender, EventArgs e)
    {
        try
        {
            Message response = await client.RequestRateAsync(fromInput.Text.Trim(), toInput.Text.Trim());
            if (response.Type == "RATE_RESULT") outputBox.AppendText($"1 {response.From} = {response.Rate} {response.To}{Environment.NewLine}");
            else outputBox.AppendText((response.Text ?? "Ошибка запроса") + Environment.NewLine);
            if (response.Type == "LIMIT") await Disconnect();
        }
        catch (Exception ex) { outputBox.AppendText($"Ошибка обмена: {ex.Message}{Environment.NewLine}"); await Disconnect(); }
    }

    private async void disconnectButton_Click(object? sender, EventArgs e) => await Disconnect();

    private async Task Disconnect()
    {
        if (connected) await client.DisconnectAsync();
        connected = false; connectButton.Enabled = true; disconnectButton.Enabled = false; requestButton.Enabled = false;
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        await client.DisposeAsync();
        base.OnFormClosing(e);
    }
}
