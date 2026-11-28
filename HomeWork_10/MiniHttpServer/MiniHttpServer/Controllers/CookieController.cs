using System.Net;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public sealed class CookieController : BaseController
{
    [Get]
    public IHttpResult Set()
    {
        Context.Response.SetHttpCookie(new Cookie("testCookie", "HelloWorld", "/")
        { HttpOnly = true, Expires = DateTime.UtcNow.AddMinutes(30) });
        return Html("<h1>Cookie установлена</h1>");
    }

    [Get]
    public IHttpResult Get() => Json(new { Value = Context.Request.Cookies["testCookie"]?.Value });

    [Get]
    public IHttpResult Delete()
    {
        Context.Response.SetHttpCookie(new Cookie("testCookie", string.Empty, "/")
        { HttpOnly = true, Expires = DateTime.UtcNow.AddDays(-1) });
        return Html("<h1>Cookie удалена</h1>");
    }
}
