using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Catan.Core;
public sealed class HttpServer
{
    private readonly Router _router;
    private readonly string _staticRoot;
    private readonly ConcurrentDictionary<long, Task> _requests = new();
    private readonly SemaphoreSlim _slots = new(64);
    private long _requestId;
    public HttpServer(Router router, string root)
    {
        _router = router;
        _staticRoot = root;
    }

    public static string? SafeFile(string root, string path)
    {
        string fullPath = Path.GetFullPath(Path.Combine(root, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
        string prefix = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
    }

    public async Task Run(string prefix, CancellationToken cancellation)
    {
        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();
        Log("server started " + prefix);
        // stop accepting requests when shutdown is requested
        using var registration = cancellation.Register(() => StopListener(listener));
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                try
                {
                    await _slots.WaitAsync(cancellation);
                }
                catch (OperationCanceledException)when (cancellation.IsCancellationRequested)
                {
                    break;
                }

                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception exception)when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                {
                    _slots.Release();
                    if (cancellation.IsCancellationRequested)
                        break;
                    Log("listener failed " + exception);
                    // recover transient accept failures without exiting the host
                    if (!listener.IsListening)
                        throw new InvalidOperationException("HTTP listener stopped unexpectedly", exception);
                    await Task.Delay(250, cancellation);
                    continue;
                }

                long id = Interlocked.Increment(ref _requestId);
                Task request = HandleSafeAsync(context, cancellation);
                _requests[id] = request;
                _ = ObserveCompletionAsync(id, request);
            }
        }
        finally
        {
            StopListener(listener);
            // observe in flight requests before releasing application services
            await Task.WhenAll(_requests.Values);
            Log("server stopped");
        }
    }

    private async Task ObserveCompletionAsync(long id, Task request)
    {
        try
        {
            await request;
        }
        finally
        {
            _requests.TryRemove(id, out _);
            _slots.Release();
        }
    }

    private async Task HandleSafeAsync(HttpListenerContext context, CancellationToken shutdown)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(shutdown);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; style-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
            var request = new Request(context);
            if (await TryServeStaticAsync(request, timeout.Token))
                return;
            await request.Read(timeout.Token);
            Response result = await _router.Dispatch(request).WaitAsync(timeout.Token);
            context.Response.StatusCode = result.Status;
            context.Response.ContentType = result.ContentType;
            context.Response.Headers["Cache-Control"] = "no-store";
            if (result.Location != null)
                context.Response.RedirectLocation = result.Location;
            await WriteAsync(context.Response, result.Body, timeout.Token);
        }
        catch (InvalidDataException)
        {
            await TryWriteErrorAsync(context, 413, "Форма слишком большая");
        }
        catch (OperationCanceledException)
        {
            await TryWriteErrorAsync(context, 408, "Время ожидания запроса истекло");
        }
        catch (Exception exception)
        {
            Log("request failed " + exception);
            await TryWriteErrorAsync(context, 500, "<h1>Не удалось обработать запрос</h1><a href='/'>На главную</a>");
        }
        finally
        {
            // client disconnects must not escape the request boundary
            try
            {
                Log($"{context.Request.HttpMethod} {context.Request.RawUrl} {context.Response.StatusCode}");
                context.Response.Close();
            }
            catch (Exception exception)
            {
                Log("response close failed " + exception.Message);
            }
        }
    }

    private async Task<bool> TryServeStaticAsync(Request request, CancellationToken cancellation)
    {
        if (request.Method != "GET" || (!request.Path.StartsWith("/assets/") && request.Path != "/rules"))
            return false;
        string? file = SafeFile(_staticRoot, request.Path == "/rules" ? "rules.html" : request.Path);
        if (file == null || !File.Exists(file))
            return false;
        request.Context.Response.ContentType = Path.GetExtension(file) switch
        {
            ".css" => "text/css; charset=utf-8",
            ".js" => "application/javascript; charset=utf-8",
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            ".jpg" => "image/jpeg",
            ".pdf" => "application/pdf",
            ".ttf" => "font/ttf",
            _ => "text/html; charset=utf-8"
        };
        await using var stream = File.OpenRead(file);
        request.Context.Response.ContentLength64 = stream.Length;
        await stream.CopyToAsync(request.Context.Response.OutputStream, cancellation);
        return true;
    }

    private static async Task WriteAsync(HttpListenerResponse response, string body, CancellationToken cancellation)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(body);
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes, cancellation);
    }

    private static async Task TryWriteErrorAsync(HttpListenerContext context, int status, string message)
    {
        try
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = "text/html; charset=utf-8";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await WriteAsync(context.Response, message, timeout.Token);
        }
        catch (Exception exception)
        {
            Log("error response unavailable " + exception.Message);
        }
    }

    private static void StopListener(HttpListener listener)
    {
        try
        {
            listener.Stop();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static void Log(string message)
    {
        try
        {
            Console.Error.WriteLine($"[{DateTimeOffset.Now:O}] {message}");
        }
        catch (IOException)
        {
        }
    }
}

