using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace JobFlow.Web.Models;

public static class RichTextContent
{
    private static readonly HashSet<string> AllowedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "h2", "h3", "strong", "b", "em", "i", "s", "del", "code", "pre",
        "ul", "ol", "li", "blockquote", "br", "a"
    };

    private static readonly Regex TagToken = new("<[^>]*>", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex ParsedTag = new("^<\\s*(/?)\\s*([a-zA-Z][a-zA-Z0-9]*)\\b([^>]*)>$", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex HrefAttribute = new("(?:^|\\s)href\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)'|([^\\s>]+))", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Markup = new("<[^>]*>", RegexOptions.Compiled | RegexOptions.Singleline);

    public static string Sanitize(string? html)
    {
        if (string.IsNullOrEmpty(html)) return "";

        var output = new StringBuilder(html.Length);
        var cursor = 0;
        foreach (Match token in TagToken.Matches(html))
        {
            output.Append(HtmlEncoder.Default.Encode(html[cursor..token.Index]));
            cursor = token.Index + token.Length;

            var parsed = ParsedTag.Match(token.Value);
            if (!parsed.Success)
            {
                output.Append(HtmlEncoder.Default.Encode(token.Value));
                continue;
            }

            var closing = parsed.Groups[1].Value == "/";
            var tag = parsed.Groups[2].Value.ToLowerInvariant();
            if (!AllowedTags.Contains(tag)) continue;

            if (closing)
            {
                if (tag != "br") output.Append("</").Append(tag).Append('>');
                continue;
            }

            if (tag == "br")
            {
                output.Append("<br>");
                continue;
            }

            output.Append('<').Append(tag);
            if (tag == "a")
            {
                var href = HrefAttribute.Match(parsed.Groups[3].Value);
                if (href.Success)
                {
                    var value = WebUtility.HtmlDecode(href.Groups[1].Success
                        ? href.Groups[1].Value
                        : href.Groups[2].Success ? href.Groups[2].Value : href.Groups[3].Value).Trim();
                    if (IsSafeLink(value))
                    {
                        output.Append(" href=\"").Append(HtmlEncoder.Default.Encode(value)).Append('"');
                    }
                }
                output.Append(" rel=\"nofollow noopener noreferrer\"");
            }
            output.Append('>');
        }

        output.Append(HtmlEncoder.Default.Encode(html[cursor..]));
        return output.ToString();
    }

    public static string? SanitizeOptional(string? html)
    {
        var sanitized = Sanitize(html);
        return HasText(sanitized) ? sanitized : null;
    }

    public static bool HasText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return false;
        var text = WebUtility.HtmlDecode(Markup.Replace(html, " "));
        return !string.IsNullOrWhiteSpace(text.Replace('\u00a0', ' '));
    }

    private static bool IsSafeLink(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("//", StringComparison.Ordinal) || value.Contains('\\')) return false;
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute))
        {
            return absolute.Scheme is "http" or "https" or "mailto";
        }

        return !value.Contains(':');
    }
}
