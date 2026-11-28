using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Services.Authentication;
using MyHttpServer.Core.ContentTypes;
using MyHttpServer.Core.Handlers;
using HttpServa.Tests.TestSupport;

namespace HttpServa.Tests;

[TestClass]
public sealed class AuthenticationTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [TestMethod]
    public void Session_CreatedAndResolvesUser()
    {
        var service = new UserSessionService();
        string id = service.CreateSession(42);
        Assert.IsTrue(Guid.TryParseExact(id, "N", out _));
        Assert.AreEqual(42, service.GetUserId(id));
    }

    [TestMethod]
    [DataRow(null)] [DataRow("")] [DataRow(" ")] [DataRow("unknown")]
    public void Session_MissingIsAnonymous(string? id)
    {
        var service = new UserSessionService();
        Assert.IsNull(service.GetUserId(id));
        service.RemoveSession(id);
    }

    [TestMethod]
    public void Session_ExpiresAtThirtyMinutes()
    {
        var clock = new Clock();
        var service = new UserSessionService(clock);
        string id = service.CreateSession(1);
        clock.Now += TimeSpan.FromMinutes(30) - TimeSpan.FromTicks(1);
        Assert.AreEqual(1, service.GetUserId(id));
        clock.Now += TimeSpan.FromTicks(1);
        Assert.IsNull(service.GetUserId(id));
        clock.Now -= TimeSpan.FromMinutes(30);
        Assert.IsNull(service.GetUserId(id)); // Expired records are removed.
    }

    [TestMethod]
    public void Session_RemovedAndOtherSessionSurvives()
    {
        var service = new UserSessionService();
        string first = service.CreateSession(1), second = service.CreateSession(2);
        service.RemoveSession(first);
        service.RemoveSession(first);
        Assert.IsNull(service.GetUserId(first));
        Assert.AreEqual(2, service.GetUserId(second));
    }

    [TestMethod]
    public void Sessions_AreUniqueUnderConcurrency()
    {
        var service = new UserSessionService();
        var ids = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, 1000, i => ids.Add(service.CreateSession(i)));
        Assert.AreEqual(1000, ids.Distinct().Count());
        Assert.IsTrue(ids.All(id => service.GetUserId(id).HasValue));
    }

    private static ControllersHandler CreateHandler(UserSessionService service)
    {
        var handler = new ControllersHandler(new ResponseWriter(new ContentTypeResolver()), service);
        handler.MapController<AuthController>();
        handler.MapController<CookieController>();
        handler.MapController<ProtectedController>();
        handler.MapController(() => new UserController(null!, null!, ""));
        return handler;
    }

    [Controller, Authorize]
    public sealed class ProtectedController : BaseController
    {
        [Get] public IHttpResult Index() => Json(new { Success = true });
    }

    [TestMethod]
    public void Authorization_RecognizesMethodAndClassAttributes()
    {
        var clock = new Clock();
        var service = new UserSessionService(clock);
        var handler = CreateHandler(service);
        var publicMethod = typeof(AuthController).GetMethod("Index")!;
        var privateMethod = typeof(UserController).GetMethod("Profile")!;
        var classMethod = typeof(ProtectedController).GetMethod("Index")!;
        Assert.IsTrue(handler.IsAuthorized(null, typeof(AuthController), publicMethod));
        Assert.IsFalse(handler.IsAuthorized(null, typeof(UserController), privateMethod));
        Assert.IsFalse(handler.IsAuthorized("unknown", typeof(ProtectedController), classMethod));
        string id = service.CreateSession(1);
        Assert.IsTrue(handler.IsAuthorized(id, typeof(UserController), privateMethod));
        Assert.IsTrue(handler.IsAuthorized(id, typeof(ProtectedController), classMethod));
        clock.Now += TimeSpan.FromMinutes(30);
        Assert.IsFalse(handler.IsAuthorized(id, typeof(UserController), privateMethod));
    }

    [TestMethod]
    public async Task Login_Profile_Logout_RejectsReusedCookie()
    {
        var service = new UserSessionService();
        var handler = CreateHandler(service);
        async Task Handle(System.Net.HttpListenerContext context) => Assert.IsTrue(await handler.HandleAsync(context));

        Assert.AreEqual(401, (await HttpTestHost.RunAsync("/user/profile", "GET", Handle)).StatusCode);
        var login = await HttpTestHost.RunAsync("/auth/login", "POST", Handle, "login=student&password=test123");
        Assert.AreEqual(200, login.StatusCode);
        StringAssert.Contains(login.Body, "\"Success\":true");
        string header = login.Cookies.Single();
        StringAssert.Contains(header.ToLowerInvariant(), "httponly");
        StringAssert.Contains(header.ToLowerInvariant(), "path=/");
        string cookie = header.Split(';')[0];
        string id = cookie.Split('=')[1];
        Assert.AreEqual(1, service.GetUserId(id));
        Assert.AreEqual(200, (await HttpTestHost.RunAsync("/user/profile", "GET", Handle, cookie: cookie)).StatusCode);
        Assert.AreEqual(200, (await HttpTestHost.RunAsync("/protected/index", "GET", Handle, cookie: cookie)).StatusCode);
        var logout = await HttpTestHost.RunAsync("/auth/logout", "POST", Handle, cookie: cookie);
        Assert.AreEqual(200, logout.StatusCode);
        Assert.IsNull(service.GetUserId(id));
        StringAssert.Contains(logout.Cookies.Single(), "sessionId=");
        Assert.AreEqual(401, (await HttpTestHost.RunAsync("/user/profile", "GET", Handle, cookie: cookie)).StatusCode);
    }

    [TestMethod]
    public async Task InvalidCredentialsAndMissingParameters_DoNotCreateCookie()
    {
        var handler = CreateHandler(new UserSessionService());
        async Task Handle(System.Net.HttpListenerContext context) => Assert.IsTrue(await handler.HandleAsync(context));
        var invalid = await HttpTestHost.RunAsync("/auth/login", "POST", Handle, "login=student&password=wrong");
        Assert.AreEqual(401, invalid.StatusCode);
        Assert.AreEqual(0, invalid.Cookies.Length);
        Assert.AreEqual(400, (await HttpTestHost.RunAsync("/auth/login", "POST", Handle, "login=student")).StatusCode);
    }

    [TestMethod]
    public async Task Profile_RejectsUnknownAndExpiredSessions()
    {
        var clock = new Clock();
        var service = new UserSessionService(clock);
        var handler = CreateHandler(service);
        async Task Handle(System.Net.HttpListenerContext context) => Assert.IsTrue(await handler.HandleAsync(context));
        Assert.AreEqual(401, (await HttpTestHost.RunAsync("/user/profile", "GET", Handle, cookie: "sessionId=unknown")).StatusCode);
        string id = service.CreateSession(1);
        clock.Now += TimeSpan.FromMinutes(30);
        Assert.AreEqual(401, (await HttpTestHost.RunAsync("/user/profile", "GET", Handle, cookie: "sessionId=" + id)).StatusCode);
    }

    [TestMethod]
    public async Task Cookies_SetReadAndDelete()
    {
        var handler = CreateHandler(new UserSessionService());
        async Task Handle(System.Net.HttpListenerContext context) => Assert.IsTrue(await handler.HandleAsync(context));
        var set = await HttpTestHost.RunAsync("/cookie/set", "GET", Handle);
        Assert.AreEqual(200, set.StatusCode);
        StringAssert.Contains(set.Cookies.Single(), "testCookie=HelloWorld");
        var get = await HttpTestHost.RunAsync("/cookie/get", "GET", Handle, cookie: "testCookie=HelloWorld");
        StringAssert.Contains(get.Body, "\"Value\":\"HelloWorld\"");
        var empty = await HttpTestHost.RunAsync("/cookie/get", "GET", Handle);
        StringAssert.Contains(empty.Body, "\"Value\":null");
        var delete = await HttpTestHost.RunAsync("/cookie/delete", "GET", Handle);
        string header = delete.Cookies.Single();
        StringAssert.Contains(header, "testCookie=");
        string expiry = header.Split("Expires=", StringSplitOptions.None)[1].Split(';')[0];
        Assert.IsTrue(DateTimeOffset.Parse(expiry) < DateTimeOffset.UtcNow);
    }
}
