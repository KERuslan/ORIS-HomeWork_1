using System.Net.Sockets;

Console.Write("Введите имя: ");
var name = Console.ReadLine()?.Trim();
if (string.IsNullOrEmpty(name)) return;

try
{
    using var client = new TcpClient();
    await client.ConnectAsync("127.0.0.1", 8888);
    using var stream = client.GetStream();
    using var reader = new StreamReader(stream);
    using var writer = new StreamWriter(stream) { AutoFlush = true };
    await writer.WriteLineAsync(name);

    var input = Task.Run(Console.ReadLine);
    var reading = reader.ReadLineAsync();
    while (true)
    {
        if (await Task.WhenAny(input, reading) == reading)
        {
            if (await reading is not { } line)
            {
                Console.WriteLine("Сервер отключился");
                break;
            }
            Console.WriteLine(line);
            reading = reader.ReadLineAsync();
        }
        else
        {
            var message = await input;
            if (message == null) break;
            await writer.WriteLineAsync(message);
            input = Task.Run(Console.ReadLine);
        }
    }
}
catch (Exception e)
{
    Console.WriteLine(e.Message);
}
