using TCPClient;

try
{
    var client = new XClient();
    await client.ConnectAsync("127.0.0.1", 4910);
}
catch (Exception e)
{
    Console.WriteLine(e.Message);
    Environment.ExitCode = 1;
}
