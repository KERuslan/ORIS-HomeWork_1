using System.Net;
using MyHttpServer.Core.Handlers;

namespace MiniHttpServer.Framework.Results;

public sealed class HtmlResult(string html, int statusCode = 200) : IHttpResult
{
    public Task ExecuteAsync(HttpListenerContext context, ResponseWriter writer) =>
        writer.SendTextAsync(context, html, statusCode: statusCode);
}
