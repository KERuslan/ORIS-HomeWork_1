using Catan.Core;
using System.Net;
using System.Net.Sockets;

internal static class ServerLifetimeTests
{
    public static async Task RunAsync()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        string prefix = $"http://127.0.0.1:{port}/";
        var router = new Router();
        router.Map("GET", "/health", _ => Task.FromResult(new Response("alive")));
        router.Map("GET", "/throw", _ => throw new InvalidOperationException("test failure"));
        router.Map("GET", "/large", _ => Task.FromResult(new Response(new string ('a', 1000000))));
        using var shutdown = new CancellationTokenSource();
        Task server = new HttpServer(router, Path.GetTempPath()).Run(prefix, shutdown.Token);
        using var client = new HttpClient
        {
            BaseAddress = new Uri(prefix),
            Timeout = TimeSpan.FromSeconds(5)
        };
        try
        {
            if ((await client.GetAsync("throw")).StatusCode != HttpStatusCode.InternalServerError)
                throw new Exception("handler failure was not converted to 500");
            // close the client before the response is complete
            using (var socket = new TcpClient())
            {
                await socket.ConnectAsync(IPAddress.Loopback, port);
                await socket.GetStream().WriteAsync(System.Text.Encoding.ASCII.GetBytes($"GET /large HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\n\r\n"));
            }

            await Task.WhenAll(Enumerable.Range(0, 100).Select(async _ =>
            {
                if (await client.GetStringAsync("health") != "alive")
                    throw new Exception("concurrent request failed");
            }));
            await Task.Delay(TimeSpan.FromSeconds(10));
            if (server.IsCompleted || await client.GetStringAsync("health") != "alive")
                throw new Exception("server stopped while idle");
        }
        finally
        {
            shutdown.Cancel();
            await server.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }
}
