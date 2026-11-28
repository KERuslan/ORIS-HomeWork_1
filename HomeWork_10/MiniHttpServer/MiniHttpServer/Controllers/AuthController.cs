using System.Net;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public sealed class AuthController : BaseController
{
    [Get]
    public IHttpResult Index() => new SteamPageResult();

    [Post]
    public IHttpResult Login(string login, string password)
    {
        if (login != "student" || password != "test123")
            return Json(new { Success = false, Message = "Неверный логин или пароль" }, 401);

        SessionService.RemoveSession(Context.Request.Cookies["sessionId"]?.Value);
        string sessionId = SessionService.CreateSession(1);
        Context.Response.SetHttpCookie(new Cookie("sessionId", sessionId, "/")
        {
            HttpOnly = true, Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddMinutes(30)
        });
        return Json(new { Success = true, Message = "Вход выполнен" });
    }

    [Post]
    public IHttpResult Logout()
    {
        SessionService.RemoveSession(Context.Request.Cookies["sessionId"]?.Value);
        Context.Response.SetHttpCookie(new Cookie("sessionId", string.Empty, "/")
        {
            HttpOnly = true, Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddDays(-1)
        });
        return Json(new { Success = true, Message = "Выход выполнен" });
    }
}
