using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.HtmlTemplating;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;

namespace MiniHttpServer.Controllers;

[Controller]
public sealed class UserController(IOrmContext orm, IHtmlTemplateRenderer renderer, string templateRoot)
    : BaseController
{
    [Get]
    [Authorize]
    public IHttpResult Profile() => new SteamPageResult(profile: true);
    public async Task<IHttpResult> List()
    {
        var users = await orm.GetAllAsync<User>("Users");
        return new PageResult(Path.Combine(templateRoot, "User", "List.html"), new { Users = users }, renderer);
    }
}
