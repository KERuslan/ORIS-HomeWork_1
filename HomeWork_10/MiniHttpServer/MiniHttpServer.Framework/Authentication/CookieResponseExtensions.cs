using System.Globalization;
using System.Net;

namespace MiniHttpServer.Framework.Authentication;

public static class CookieResponseExtensions
{
    // HttpListener on Windows omits HttpOnly when serializing Cookie objects.
    // Emit the standard attributes explicitly so browsers receive them as well.
    public static void SetHttpCookie(this HttpListenerResponse response, Cookie cookie)
    {
        string header = $"{cookie.Name}={cookie.Value}; Path={cookie.Path}";
        if (cookie.Expires != DateTime.MinValue)
            header += "; Expires=" + cookie.Expires.ToUniversalTime().ToString("R", CultureInfo.InvariantCulture);
        if (cookie.HttpOnly) header += "; HttpOnly";
        if (cookie.Secure) header += "; Secure";
        response.Headers.Add("Set-Cookie", header);
    }
}
