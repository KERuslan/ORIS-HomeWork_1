using System.Net;
using System.Reflection;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MyHttpServer.Core.Handlers;

public sealed class ControllersHandler : IRequestHandler
{
    private readonly ResponseWriter writer;
    private readonly IUserSessionService? _sessionService;
    private readonly Dictionary<(string Verb, string Path), (Type Type, MethodInfo Method)> _actions = new();
    private readonly Dictionary<Type, Func<BaseController>> _factories = new();

    // Preserves the delegate routes used in previous homework.
    public ControllersHandler(ResponseWriter writer) => this.writer = writer;
    public ControllersHandler(ResponseWriter writer, IUserSessionService sessionService) : this(writer)
        => _sessionService = sessionService;

    public void MapController<T>(Func<T>? factory = null) where T : BaseController
    {
        if (_sessionService is null) throw new InvalidOperationException("A session service is required.");
        Type type = typeof(T);
        _factories.Add(type, factory is null ? () => (BaseController)Activator.CreateInstance(type)! : () => factory());
        if (!type.IsDefined(typeof(ControllerAttribute), true))
            throw new ArgumentException("ControllerAttribute is required.");
        string name = type.Name.EndsWith("Controller") ? type.Name[..^10] : type.Name;
        foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            string? verb = method.IsDefined(typeof(GetAttribute), true) ? "GET"
                : method.IsDefined(typeof(PostAttribute), true) ? "POST" : null;
            if (verb is not null)
                _actions.Add((verb, $"/{name}/{method.Name}".ToLowerInvariant()), (type, method));
        }
    }

    public bool IsAuthorized(string? sessionId, Type controllerType, MethodInfo method)
    {
        bool required = controllerType.IsDefined(typeof(AuthorizeAttribute), true)
            || method.IsDefined(typeof(AuthorizeAttribute), true);
        return !required || _sessionService?.GetUserId(sessionId) is not null;
    }
    private readonly Dictionary<string, Func<Task<IHttpResult>>> _getRoutes = new(StringComparer.OrdinalIgnoreCase);

    public void MapGet(string path, Func<Task<IHttpResult>> action) => _getRoutes.Add(path, action);

    public async Task<bool> HandleAsync(HttpListenerContext context)
    {
        string? path = context.Request.Url?.AbsolutePath;
        string verb = context.Request.HttpMethod == "HEAD" ? "GET" : context.Request.HttpMethod;
        if (path is not null && _actions.TryGetValue((verb, path.ToLowerInvariant()), out var route))
        {
            if (!IsAuthorized(context.Request.Cookies["sessionId"]?.Value, route.Type, route.Method))
            {
                await new JsonResult(new { Message = "Требуется вход" }, 401).ExecuteAsync(context, writer);
                return true;
            }

            var values = context.Request.QueryString;
            if (verb == "POST")
            {
                string contentType = context.Request.ContentType?.Split(';')[0].Trim() ?? "";
                if (!contentType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase)
                    && context.Request.HasEntityBody)
                {
                    await new JsonResult(new { Message = "Ожидается HTML-форма" }, 415).ExecuteAsync(context, writer);
                    return true;
                }
                using var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding);
                values = new System.Collections.Specialized.NameValueCollection();
                foreach (string pair in (await reader.ReadToEndAsync()).Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] parts = pair.Split('=', 2);
                    values.Add(WebUtility.UrlDecode(parts[0]), WebUtility.UrlDecode(parts.Length == 2 ? parts[1] : ""));
                }
            }
            var parameters = route.Method.GetParameters();
            if (parameters.Any(p => values[p.Name!] is null))
            {
                await new JsonResult(new { Message = "Не переданы обязательные параметры" }, 400).ExecuteAsync(context, writer);
                return true;
            }
            var controller = _factories[route.Type]();
            controller.Initialize(context, _sessionService!);
            object? returned = route.Method.Invoke(controller, parameters.Select(p => (object?)values[p.Name!]).ToArray());
            var actionResult = returned is Task<IHttpResult> task ? await task : (IHttpResult)returned!;
            await actionResult.ExecuteAsync(context, writer);
            return true;
        }
        if (context.Request.HttpMethod is not ("GET" or "HEAD") || path is null
            || !_getRoutes.TryGetValue(path, out var action))
            return false;

        IHttpResult result = await action();
        await result.ExecuteAsync(context, writer);
        return true;
    }
}
