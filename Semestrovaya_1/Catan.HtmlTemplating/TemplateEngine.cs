using System.Collections;
using System.Net;
using System.Reflection;
using System.Text;

namespace Catan.Core;
// render values and nested template blocks
public sealed class TemplateEngine
{
    public string Render(string template, object model) => RenderScope(template, model, model);
    // resolve dotted paths within the current scope
    private static object? Resolve(object? model, string path)
    {
        object? value = model;
        string[] parts = path.Trim().Split('.');
        foreach (string part in parts)
        {
            if (part == "this")
                continue;
            if (value is IDictionary<string, object?> dictionary)
            {
                dictionary.TryGetValue(part, out value);
            }
            else if (value != null)
            {
                PropertyInfo? property = value.GetType().GetProperty(part,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                value = property?.GetValue(value);
            }
        }
        return value;
    }

    // preserve the root model inside loops
    private string RenderScope(string source, object? model, object root)
    {
        var output = new StringBuilder();
        int pos = 0;
        while (pos < source.Length)
        {
            int begin = source.IndexOf("{{", pos, StringComparison.Ordinal);
            if (begin < 0)
            {
                output.Append(source[pos..]);
                break;
            }

            output.Append(source[pos..begin]);
            bool raw = source.AsSpan(begin).StartsWith("{{{");
            string close = raw ? "}}}" : "}}";
            int end = source.IndexOf(close, begin, StringComparison.Ordinal);
            if (end < 0)
                throw new FormatException("Unclosed template expression");
            string token = source[(begin + (raw ? 3 : 2))..end].Trim();
            pos = end + close.Length;
            if (token.StartsWith("#"))
            {
                var parts = token[1..].Split(' ', 2);
                if (parts.Length != 2 || parts[0] is not ("if" or "each"))
                    throw new FormatException("Invalid block");
                int depth = 1, scan = pos, alternate = -1, finish = -1, after = 0;
                while (scan < source.Length)
                {
                    int a = source.IndexOf("{{", scan, StringComparison.Ordinal);
                    if (a < 0)
                        break;
                    int b = source.IndexOf("}}", a, StringComparison.Ordinal);
                    if (b < 0)
                        break;
                    var t = source[(a + 2)..b].Trim();
                    if (t.StartsWith('#'))
                        depth++;
                    if (t.StartsWith('/'))
                    {
                        depth--;
                        if (depth == 0)
                        {
                            if (t != "/" + parts[0])
                                throw new FormatException("Mismatched block");
                            finish = a;
                            after = b + 2;
                            break;
                        }
                    }

                    if (t == "else" && depth == 1)
                        alternate = a;
                    scan = b + 2;
                }

                if (finish < 0)
                    throw new FormatException("Unclosed block");
                var value = Resolve(model, parts[1]);
                if (parts[0] == "each")
                {
                    if (value is IEnumerable items && value is not string)
                        foreach (var item in items)
                            output.Append(RenderScope(source[pos..finish], item, root));
                }
                else
                {
                    bool yes = value is bool b ? b : value is not null && value.ToString() != "";
                    string content = yes ? source[pos..(alternate < 0 ? finish : alternate)] : alternate < 0 ? "" : source[(alternate + 8)..finish];
                    output.Append(RenderScope(content, model, root));
                }

                pos = after;
            }
            else if (token.StartsWith('/') || token == "else")
                throw new FormatException("Unexpected block close");
            else
            {
                object? value = token.StartsWith("root.") ? Resolve(root, token[5..]) : Resolve(model, token);
                output.Append(raw ? value?.ToString() : WebUtility.HtmlEncode(value?.ToString() ?? ""));
            }
        }

        return output.ToString();
    }
}
