using System.Net;
using System.Text.Json;
using MyHttpServer.Core.Handlers;

namespace MiniHttpServer.Framework.Results;

public sealed class JsonResult(object data, int statusCode = 200) : IHttpResult
{
    public Task ExecuteAsync(HttpListenerContext context, ResponseWriter writer) =>
        writer.SendTextAsync(context, JsonSerializer.Serialize(data), "application/json; charset=utf-8", statusCode);
}
