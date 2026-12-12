using Catan.Core;
using Catan.Models;
using Npgsql;
using System.Text.Json;

namespace Catan.Controllers;

public class HomeController : BaseController
{
    public HomeController(NpgsqlDataSource source, string views, Sessions sessions)
        : base(source, views, sessions)
    {
    }

    public async Task<Response> Home(Request request)
    {
        HomePageModel model = new HomePageModel();
        List<Article> articles = await Repo<Article>().All();
        foreach (Article article in articles)
        {
            if (article.Published && model.Articles.Count < 3)
                model.Articles.Add(article);
        }
        model.Resources = await ResourceCards();
        model.Rooms = (await Repo<Room>().All()).Count;
        return Page(request, "Катан", "home", model);
    }

    private async Task<List<ResourceCard>> ResourceCards()
    {
        List<Resource> resources = await Repo<Resource>().All();
        List<ResourceCard> cards = new List<ResourceCard>();
        foreach (Resource resource in resources)
        {
            cards.Add(new ResourceCard
            {
                Id = resource.Id,
                Name = resource.Name,
                Terrain = resource.Terrain,
                Description = resource.Description,
                Details = resource.Details,
                Icon = resource.Icon,
                Hex = resource.Hex,
                HexDetails = resource.HexDetails,
                Image = AssetCatalog.IconPath(resource.Icon)
            });
        }
        return cards;
    }

    public async Task<Response> Resources(Request request)
    {
        List<ResourceCard> cards = await ResourceCards();
        return Page(request, "Ресурсы и местность", "resources", cards);
    }

    public async Task<Response> Journal(Request request)
    {
        List<Article> articles = await Repo<Article>().All();
        List<Article> published = new List<Article>();
        foreach (Article article in articles)
        {
            if (article.Published)
                published.Add(article);
        }
        return Page(request, "Дневник колонизатора", "journal", published);
    }

    public async Task<Response> Article(Request request)
    {
        string? slug = request.Context.Request.QueryString["slug"];
        List<Article> articles = await Repo<Article>().All();
        foreach (Article article in articles)
        {
            if (article.Slug == slug && article.Published)
                return Page(request, article.Title, "article", article);
        }
        return Error(request, "Материал не найден.");
    }

    public async Task<Response> Rooms(Request request)
    {
        List<Room> rooms = await Repo<Room>().All();
        return Page(request, "Комнаты", "rooms", rooms);
    }

    public async Task<Response> RoomList(Request request)
    {
        List<Room> rooms = await Repo<Room>().All();
        string json = JsonSerializer.Serialize(rooms);
        return new Response(json, 200, "application/json; charset=utf-8");
    }

    public async Task<Response> Game(Request request)
    {
        int.TryParse(request.Context.Request.QueryString["room"], out int id);
        if (id > 0 && await Repo<Room>().Find(id) == null)
            return Error(request, "Эта комната удалена.");
        return Page(request, "Игра пока недоступна", "error", new ErrorPageModel
        {
            Code = "ALPHA",
            Message = "Онлайн-игра ещё в разработке. Пока можно создавать комнаты и читать правила."
        }, 503);
    }

    public Task<Response> NotFound(Request request)
    {
        return Task.FromResult(Error(request, "Такой страницы нет. Проверьте адрес или вернитесь на главную."));
    }
    public async Task<Response> CreateRoom(Request r)
    {
        var denied = Guard(r);
        if (denied != null)
            return denied;
        var name = r.Field("name");
        var host = r.Field("host");
        var desc = r.Field("description");
        if (name.Length is < 3 or > 80 || !Validation.ValidName(host) || desc.Length > 1000 || !int.TryParse(r.Field("capacity"), out int cap) || cap is < 3 or > 6)
            return Page(r, "Новая комната", "rooms", await Repo<Room>().All(), 422, "Проверьте название (3–80), имя (2–40), описание (до 1000) и число игроков (3–6).");
        var room = new Room
        {
            Name = name,
            Host = host,
            Description = desc,
            Capacity = cap
        };
        await Repo<Room>().Save(room);
        return Redirect("/game?room=" + room.Id);
    }


}
