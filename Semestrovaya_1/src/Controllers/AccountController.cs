using Catan.Core;
using Catan.Models;
using Npgsql;

namespace Catan.Controllers;

public class AccountController : BaseController
{
    private readonly Sessions sessions;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (int Count, DateTime Until)> attempts = new();

    public AccountController(NpgsqlDataSource source, string views, Sessions sessionStore)
        : base(source, views, sessionStore)
    {
        sessions = sessionStore;
    }

    public Task<Response> LoginPage(Request request)
    {
        return Task.FromResult(Page(request, "Вход администратора", "login"));
    }

    public Task<Response> Logout(Request request)
    {
        Response? denied = Guard(request);
        if (denied != null)
            return Task.FromResult(denied);
        sessions.Remove(Session(request).Token);
        return Task.FromResult(Redirect("/"));
    }
    public async Task<Response> Login(Request r)
    {
        var denied = Guard(r);
        if (denied != null)
            return denied;
        var key = r.Context.Request.RemoteEndPoint?.Address.ToString() ?? "unknown";
        var a = attempts.GetOrAdd(key, _ => (0, DateTime.UtcNow.AddMinutes(10)));
        if (a.Until < DateTime.UtcNow)
            a = (0, DateTime.UtcNow.AddMinutes(10));
        if (a.Count >= 8)
            return Page(r, "Подождите", "login", null, 429, "Слишком много попыток. Повторите через 10 минут.");
        User? user = null;
        List<User> users = await Repo<User>().All();
        foreach (User candidate in users)
        {
            if (candidate.Login == r.Field("login"))
            {
                user = candidate;
                break;
            }
        }
        if (user == null || !Sessions.Verify(r.Field("password"), user.PasswordHash))
        {
            attempts[key] = (a.Count + 1, a.Until);
            return Page(r, "Вход", "login", null, 401, "Неверный логин или пароль.");
        }

        attempts.TryRemove(key, out _);
        Cookie(r, sessions.Login(Session(r), user.Login));
        return Redirect("/admin");
    }


}
