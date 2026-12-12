using Catan.Core;
using Catan.Models;
using Npgsql;

namespace Catan.Controllers;

public class AdminController : BaseController
{
    public AdminController(NpgsqlDataSource source, string views, Sessions sessions)
        : base(source, views, sessions)
    {
    }

    private string Kind(Request request)
    {
        return request.Context.Request.QueryString["kind"] ?? request.Field("kind");
    }

    public async Task<Response> Index(Request request)
    {
        Response? denied = Guard(request, true);
        if (denied != null)
            return denied;
        string kind = Kind(request);
        if (kind == "")
            kind = "articles";
        AdminPageModel model = new AdminPageModel();
        model.Kind = kind;
        model.Saved = request.Context.Request.QueryString["saved"] == "1";
        switch (kind)
        {
            case "articles":
                foreach (Article article in await Repo<Article>().All())
                {
                    model.Rows.Add(new AdminRow { Id = article.Id, Title = article.Title,
                        Detail = article.Category, Status = article.Published ? "Опубликовано" : "Черновик" });
                }
                break;
            case "resources":
                foreach (Resource resource in await Repo<Resource>().All())
                {
                    model.Rows.Add(new AdminRow { Id = resource.Id, Title = resource.Name,
                        Detail = resource.Terrain, Status = "В справочнике" });
                }
                break;
            case "rooms":
                foreach (Room room in await Repo<Room>().All())
                {
                    model.Rows.Add(new AdminRow { Id = room.Id, Title = room.Name,
                        Detail = room.Host, Status = room.Status });
                }
                break;
            default:
                return Error(request, "Раздел не найден.");
        }
        model.Count = model.Rows.Count;
        return Page(request, "Управление сайтом", "admin", model);
    }

    private async Task<Entity?> GetEntity(string kind, int id)
    {
        switch (kind)
        {
            case "articles":
                return id == 0 ? new Article() : await Repo<Article>().Find(id);
            case "resources":
                return id == 0 ? new Resource() : await Repo<Resource>().Find(id);
            case "rooms":
                return id == 0 ? new Room() : await Repo<Room>().Find(id);
            default:
                return null;
        }
    }

    private EditorField TextField(string key, string label, string value, int max, bool multiline = false, bool required = true)
    {
        return new EditorField { Key = key, Label = label, Value = value,
            MaxLength = max, Long = multiline, Required = required };
    }

    private EditorField ImageField(string key, string label, string value)
    {
        EditorField field = new EditorField { Key = key, Label = label, Picker = true };
        foreach (var icon in AssetCatalog.Icons)
        {
            if (key == "Hex" && !AssetCatalog.HasHex(icon.Key))
                continue;
            field.Choices.Add(new IconChoice { Key = icon.Key, Label = icon.Label,
                Image = AssetCatalog.IconPath(icon.Key), Field = key, Selected = icon.Key == value });
        }
        return field;
    }

    private Response Editor(Request request, Entity entity, string kind, string error = "", int status = 200)
    {
        EditorPageModel model = new EditorPageModel { Kind = kind, Id = entity.Id };
        List<EditorField> fields = model.Fields;
        if (entity is Article article)
        {
            fields.Add(TextField("Title", "Заголовок", article.Title, 120));
            fields.Add(TextField("Slug", "Адрес (латиница и дефис)", article.Slug, 80));
            fields.Add(TextField("Category", "Категория", article.Category, 50));
            fields.Add(TextField("Summary", "Краткое описание", article.Summary, 1000, true));
            fields.Add(TextField("Body", "Полный текст", article.Body, 10000, true));
            fields.Add(new EditorField { Key = "Published", Label = "Опубликовать", Check = true, Checked = article.Published });
        }
        else if (entity is Resource resource)
        {
            fields.Add(TextField("Name", "Название", resource.Name, 60));
            fields.Add(TextField("Terrain", "Ландшафт", resource.Terrain, 60));
            fields.Add(TextField("Description", "Описание", resource.Description, 1000, true));
            fields.Add(TextField("Details", "Подробное описание", resource.Details, 10000, true));
            fields.Add(ImageField("Icon", "Значок рядом с названием", resource.Icon));
            fields.Add(ImageField("Hex", "Большая иллюстрация карточки", resource.Hex));
            fields.Add(TextField("HexDetails", "Описание гекса", resource.HexDetails, 10000, true));
        }
        else if (entity is Room room)
        {
            fields.Add(TextField("Name", "Название", room.Name, 80));
            fields.Add(TextField("Host", "Организатор", room.Host, 40));
            fields.Add(TextField("Description", "Описание", room.Description, 1000, true, false));
            fields.Add(TextField("Capacity", "Число игроков (3–6)", room.Capacity.ToString(), 1));
            fields.Add(TextField("Status", "Статус", room.Status, 40));
        }
        return Page(request, "Редактор", "edit", model, status, error);
    }

    public async Task<Response> Edit(Request request)
    {
        Response? denied = Guard(request, true);
        if (denied != null)
            return denied;
        int.TryParse(request.Context.Request.QueryString["id"], out int id);
        string kind = Kind(request);
        Entity? entity = await GetEntity(kind, id);
        if (entity == null)
            return Error(request, "Запись не найдена.");
        return Editor(request, entity, kind);
    }

    // assign each field explicitly before saving
    private async Task SaveArticle(Request request, Article article)
    {
        article.Title = Validation.Text(request.Field("Title"), "Заголовок", 1, 120);
        article.Slug = Validation.Text(request.Field("Slug"), "Адрес", 1, 80);
        article.Category = Validation.Text(request.Field("Category"), "Категория", 1, 50);
        article.Summary = Validation.Text(request.Field("Summary"), "Краткое описание", 1, 1000);
        article.Body = Validation.Text(request.Field("Body"), "Текст", 1, 10000);
        article.Published = request.Field("Published") == "true";
        if (!Validation.ValidSlug(article.Slug))
            throw new ArgumentException("Адрес: строчные латинские буквы, цифры и дефисы.");
        await Repo<Article>().Save(article);
    }

    private async Task SaveResource(Request request, Resource resource)
    {
        resource.Name = Validation.Text(request.Field("Name"), "Название", 1, 60);
        resource.Terrain = Validation.Text(request.Field("Terrain"), "Ландшафт", 1, 60);
        resource.Description = Validation.Text(request.Field("Description"), "Описание", 1, 1000);
        resource.Details = Validation.Text(request.Field("Details"), "Подробное описание", 1, 10000);
        resource.HexDetails = Validation.Text(request.Field("HexDetails"), "Описание гекса", 1, 10000);
        resource.Icon = request.Field("Icon");
        resource.Hex = request.Field("Hex");
        if (!AssetCatalog.HasIcon(resource.Icon) || !AssetCatalog.HasHex(resource.Hex))
            throw new ArgumentException("Выберите изображение из списка.");
        await Repo<Resource>().Save(resource);
    }

    private async Task SaveRoom(Request request, Room room)
    {
        room.Name = Validation.Text(request.Field("Name"), "Название", 3, 80);
        room.Host = request.Field("Host");
        room.Description = Validation.Text(request.Field("Description"), "Описание", 0, 1000);
        room.Status = Validation.Text(request.Field("Status"), "Статус", 1, 40);
        if (!Validation.ValidName(room.Host))
            throw new ArgumentException("Имя организатора: от 2 до 40 символов, буквы и цифры.");
        if (!int.TryParse(request.Field("Capacity"), out int capacity) || capacity < 3 || capacity > 6)
            throw new ArgumentException("Число игроков: от 3 до 6.");
        room.Capacity = capacity;
        await Repo<Room>().Save(room);
    }

    public async Task<Response> Save(Request request)
    {
        Response? denied = Guard(request, true);
        if (denied != null)
            return denied;
        if (!int.TryParse(request.Field("id"), out int id) || id < 0)
            return Error(request, "Некорректный идентификатор.", 400);
        string kind = Kind(request);
        Entity? entity = await GetEntity(kind, id);
        if (entity == null)
            return Error(request, "Запись не найдена.");
        try
        {
            if (entity is Article article)
                await SaveArticle(request, article);
            else if (entity is Resource resource)
                await SaveResource(request, resource);
            else if (entity is Room room)
                await SaveRoom(request, room);
            return Redirect("/admin?kind=" + kind + "&saved=1");
        }
        catch (ArgumentException error)
        {
            return Editor(request, entity, kind, error.Message, 422);
        }
        catch (PostgresException error) when (error.SqlState == "23505")
        {
            return Editor(request, entity, kind, "Такой адрес уже занят.", 409);
        }
    }

    public async Task<Response> Delete(Request request)
    {
        Response? denied = Guard(request, true);
        if (denied != null)
            return denied;
        if (!int.TryParse(request.Field("id"), out int id) || id < 1)
            return Error(request, "Некорректный идентификатор.", 400);
        string kind = Kind(request);
        bool deleted;
        switch (kind)
        {
            case "articles": deleted = await Repo<Article>().Delete(id); break;
            case "resources": deleted = await Repo<Resource>().Delete(id); break;
            case "rooms": deleted = await Repo<Room>().Delete(id); break;
            default: return Error(request, "Раздел не найден.");
        }
        if (!deleted)
            return Error(request, "Запись не найдена.");
        return Redirect("/admin?kind=" + kind + "&saved=1");
    }
}
