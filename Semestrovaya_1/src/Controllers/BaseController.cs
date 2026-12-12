using Catan.Core;
using Catan.Data;
using Catan.Models;
using Npgsql;
using System.Net;

namespace Catan.Controllers;

public abstract class BaseController
{
    protected readonly NpgsqlDataSource db;
    private readonly string views;
    private readonly TemplateEngine engine = new TemplateEngine();
    private readonly Sessions sessions;

    protected BaseController(NpgsqlDataSource source, string templatePath, Sessions sessionStore)
    {
        db = source;
        views = templatePath;
        sessions = sessionStore;
    }
    protected IRepository<T> Repo<T>()
        where T : Entity, new() => new Repository<T>(db);
    protected Session Session(Request r)
    {
        var s = sessions.Get(r.Context.Request.Cookies["catan"]?.Value);
        Cookie(r, s);
        return s;
    }

    protected static void Cookie(Request r, Session s) => r.Context.Response.Cookies.Add(new Cookie("catan", s.Token, "/") { HttpOnly = true, Secure = r.Context.Request.IsSecureConnection, Expires = s.Expires });
    protected static Response Redirect(string to) => new("", 303, Location: to);
    protected Response Page(Request r, string title, string template, object? data = null, int status = 200, string error = "")
    {
        var s = Session(r);
        var model = new Dictionary<string, object?>
        {
            ["Title"] = title,
            ["Csrf"] = s.Csrf,
            ["Admin"] = s.Login != null,
            ["Error"] = error,
            ["Data"] = data
        };
        var body = engine.Render(File.ReadAllText(Path.Combine(views, template + ".html")), model);
        model["Body"] = body;
        return new(engine.Render(File.ReadAllText(Path.Combine(views, "layout.html")), model), status);
    }

    protected bool ValidPost(Request r) => r.Field("csrf") == Session(r).Csrf;
    protected Response? Guard(Request r, bool admin = false)
    {
        var s = Session(r);
        if (admin && s.Login == null)
            return Redirect("/login");
        if (r.Method == "POST" && !ValidPost(r))
            return Page(r, "Сессия устарела", "error", new { Message = "Обновите страницу и отправьте форму ещё раз." }, 403);
        return null;
    }


    protected Response Error(Request request, string message, int status = 404)
    {
        return Page(request, "Ошибка", "error", new ErrorPageModel
        {
            Code = status.ToString(),
            Message = message
        }, status);
    }
}
