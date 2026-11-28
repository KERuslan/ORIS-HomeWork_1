using System.Net;
using MiniHttpServer.Framework.Results;
using MyHttpServer.Core.Handlers;

namespace MiniHttpServer;

public sealed class SteamPageResult(bool profile = false) : IHttpResult
{
    public async Task ExecuteAsync(HttpListenerContext context, ResponseWriter writer)
    {
        string root = AppContext.BaseDirectory;
        string html = await File.ReadAllTextAsync(Path.Combine(root, "static", "steam.html"));
        string script = await File.ReadAllTextAsync(Path.Combine(root, "Integration", "steam-auth.js"));
        // Adapt only the HTTP response. Original Steam files remain byte-for-byte intact.
        html = html.Replace("<head>", "<head><base href=\"/\">")
            .Replace("action=\"demo.html\" class=\"login-form\" method=\"get\"",
                "action=\"/auth/login\" class=\"login-form\" method=\"post\"")
            .Replace("id=\"login_account\"", "id=\"login_account\" name=\"login\" autocomplete=\"username\"")
            .Replace("id=\"login_password\"", "id=\"login_password\" name=\"password\" autocomplete=\"current-password\"")
            .Replace("</body>", $"<script data-profile=\"{profile.ToString().ToLowerInvariant()}\">{script}</script></body>");
        await writer.SendTextAsync(context, html);
    }
}
