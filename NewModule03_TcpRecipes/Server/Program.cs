using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Recipe.Common;

var recipes = new Dictionary<string, string>
{
    ["Омлет"] = "яйца, молоко, соль", ["Блины"] = "мука, молоко, яйца, сахар",
    ["Салат овощной"] = "помидор, огурец, соль", ["Паста"] = "макароны, сыр, соль",
    ["Сырники"] = "творог, яйцо, мука, сахар"
};
var listener = new TcpListener(IPAddress.Any, 5056);
var requests = new ConcurrentDictionary<string, Queue<DateTime>>();
listener.Start();
Console.WriteLine("Сервер рецептов слушает порт 5056. Ctrl+C для остановки.");
while (true)
{
    var client = await listener.AcceptTcpClientAsync();
    _ = Serve(client);
}

async Task Serve(TcpClient client)
{
    using (client)
    using (var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true))
    using (var writer = new StreamWriter(client.GetStream(), Encoding.UTF8, leaveOpen: true) { AutoFlush = true })
    {
        string id = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
        while (await reader.ReadLineAsync() is { } line)
        {
            var request = Wire.Decode<Request>(line);
            if (request is null || request.Exit) break;
            var queue = requests.GetOrAdd(id, _ => new Queue<DateTime>());
            string[]? result = null;
            string? error = null;
            lock (queue)
            {
                DateTime now = DateTime.UtcNow;
                while (queue.Count > 0 && now - queue.Peek() >= TimeSpan.FromHours(1)) queue.Dequeue();
                if (queue.Count >= 10) error = "Лимит: не более 10 запросов в час для одного клиента.";
                else queue.Enqueue(now);
            }
            if (error is null)
            {
                result = recipes.Where(r => request.Ingredients.All(i => r.Value.Contains(i, StringComparison.OrdinalIgnoreCase)))
                    .Select(r => $"{r.Key}: {r.Value}").ToArray();
            }
            await writer.WriteLineAsync(Wire.Encode(new Response(result ?? Array.Empty<string>(), error)));
        }
    }
}
