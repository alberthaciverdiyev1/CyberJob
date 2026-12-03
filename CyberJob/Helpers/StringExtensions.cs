using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CyberJob.Helpers;

public static class StringExtensions
{
    private static readonly Regex HtmlTagRegex = new("<[^>]*>", RegexOptions.Compiled);

    // Content-bearing tags with no text of their own (an image-only description is still "filled").
    private static readonly Regex MediaTagRegex = new(
        "<(img|iframe|video|audio|source|embed|object)\\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static string Translate(this string? jsonString, string lang = "az")
    {
        if (string.IsNullOrWhiteSpace(jsonString))
            return string.Empty;

        try
        {
            using var document = JsonDocument.Parse(jsonString);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return jsonString;

            // 1. Selected language, only if it has visible content.
            if (TryGetNonEmptyString(root, lang, out var selected))
                return selected;

            // 2. Fallback to the site's default languages in order.
            foreach (var fallbackLang in new[] { "az", "en", "ru" })
            {
                if (TryGetNonEmptyString(root, fallbackLang, out var fallback))
                    return fallback;
            }

            // 3. Any other language that actually has content.
            foreach (var property in root.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.String &&
                    HasVisibleContent(property.Value.GetString()))
                    return property.Value.GetString()!;
            }

            return string.Empty;
        }
        catch (JsonException)
        {
            // Not a translation object (plain text column), return as-is.
            return jsonString;
        }
    }

    private static bool TryGetNonEmptyString(JsonElement root, string lang, out string value)
    {
        value = string.Empty;

        if (!root.TryGetProperty(lang, out var element) ||
            element.ValueKind != JsonValueKind.String)
            return false;

        var text = element.GetString();
        if (!HasVisibleContent(text))
            return false;

        value = text!;
        return true;
    }

    /// <summary>
    /// A translation is "filled" only if it renders something. Empty HTML such as
    /// "&lt;p&gt;&lt;/p&gt;" (common in partially translated records) counts as empty,
    /// so it falls back to a language that actually has content.
    /// </summary>
    private static bool HasVisibleContent(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return false;

        if (MediaTagRegex.IsMatch(html))
            return true;

        var text = HtmlTagRegex.Replace(html, " ");
        text = WebUtility.HtmlDecode(text).Replace(' ', ' ');

        return !string.IsNullOrWhiteSpace(text);
    }
}
