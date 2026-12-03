using System.Text.Json;

namespace CyberJob.Helpers;

public static class StringExtensions
{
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

            // 1. Selected language, only if it has non-empty content.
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
                    !string.IsNullOrWhiteSpace(property.Value.GetString()))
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
        if (string.IsNullOrWhiteSpace(text))
            return false;

        value = text;
        return true;
    }
}
