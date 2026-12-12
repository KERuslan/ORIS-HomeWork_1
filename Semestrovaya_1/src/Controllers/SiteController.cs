using Catan.Core;
using Npgsql;

namespace Catan.Controllers;

// register application routes in one place
public class SiteController
{
    private readonly HomeController home;
    private readonly AccountController account;
    private readonly AdminController admin;

    public SiteController(NpgsqlDataSource db, string views)
    {
        Sessions sessions = new Sessions();
        home = new HomeController(db, views, sessions);
        account = new AccountController(db, views, sessions);
        admin = new AdminController(db, views, sessions);
    }

    public void Register(Router router)
    {
        router.NotFound = home.NotFound;
        router.Map("GET", "/", home.Home);
        router.Map("GET", "/resources", home.Resources);
        router.Map("GET", "/journal", home.Journal);
        router.Map("GET", "/article", home.Article);
        router.Map("GET", "/rooms", home.Rooms);
        router.Map("POST", "/rooms", home.CreateRoom);
        router.Map("GET", "/api/rooms", home.RoomList);
        router.Map("GET", "/game", home.Game);
        router.Map("GET", "/login", account.LoginPage);
        router.Map("POST", "/login", account.Login);
        router.Map("POST", "/logout", account.Logout);
        router.Map("GET", "/admin", admin.Index);
        router.Map("GET", "/admin/edit", admin.Edit);
        router.Map("POST", "/admin/save", admin.Save);
        router.Map("POST", "/admin/delete", admin.Delete);
    }
}
