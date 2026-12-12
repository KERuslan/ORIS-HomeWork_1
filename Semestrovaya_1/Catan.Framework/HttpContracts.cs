using System.Net;
using System.Text;

namespace Catan.Core;
public sealed record Response(string Body, int Status = 200, string ContentType = "text/html; charset=utf-8", string? Location = null);
public sealed class Request(HttpListenerContext context)
{
    public HttpListenerContext Context { get; } = context;
    public string Path => Context.Request.Url!.AbsolutePath;
    public string Method => Context.Request.HttpMethod;
    public Dictionary<string, string> Form { get; private set; } = new();

    public static Dictionary<string, string> ParseForm(string text)
    {
        Dictionary<string, string> fields = new Dictionary<string, string>();
        string[] pairs = text.Split('&', StringSplitOptions.RemoveEmptyEntries);
        foreach (string pair in pairs)
        {
            string[] parts = pair.Split('=', 2);
            string key = WebUtility.UrlDecode(parts[0]);
            string value = "";
            if (parts.Length == 2)
                value = WebUtility.UrlDecode(parts[1]);
            fields[key] = value;
        }
        return fields;
    }
    public async Task Read(CancellationToken cancellation = default)
    {
        if (Method != "POST")
            return;
        if (Context.Request.ContentLength64 > 65536)
            throw new InvalidDataException("Форма слишком большая");
        using var reader = new StreamReader(Context.Request.InputStream, Encoding.UTF8);
        var buffer = new char[65537];
        int total = 0, n;
        while (total < buffer.Length && (n = await reader.ReadAsync(buffer.AsMemory(total), cancellation)) > 0)
            total += n;
        if (total > 65536)
            throw new InvalidDataException("Форма слишком большая");
        Form = ParseForm(new string (buffer, 0, total));
    }

    public string Field(string name) => Form.GetValueOrDefault(name, "").Trim();
}

public sealed class Router
{
    readonly Dictionary<(string, string), Func<Request, Task<Response>>> routes = new();
    public Func<Request, Task<Response>>? NotFound { get; set; }
    public void Map(string method, string path, Func<Request, Task<Response>> handler) => routes[(method, path)] = handler;
    public Task<Response> Dispatch(Request r) => routes.TryGetValue((r.Method, r.Path), out var h) ? h(r) : NotFound != null ? NotFound(r) : Task.FromResult(new Response("<h1>404 — Берег не найден</h1><a href='/'>На главную</a>", 404));
}
