using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;

namespace ZmanimTray.Services;

/// <summary>
/// Plain-language explanations of each zman (Assets\zman-info.json), rewritten from the Kosher.Zmanim
/// documentation. "{GetX}" in the text names another zman, shown as it appears in the list.
/// check-zman-info.ps1 lists the explanations to update when the library's documentation changes.
/// </summary>
public static partial class ZmanInfo
{
    static Dictionary<string, Dictionary<string, string>>? _all;

    static Dictionary<string, Dictionary<string, string>> All => _all ??= Load();

    static Dictionary<string, Dictionary<string, string>> Load()
    {
        using Stream s = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/zman-info.json")).Stream;
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(s) ?? [];
    }

    [GeneratedRegex(@"\{((?:Get|ZY)\w+)\}")]
    private static partial Regex ZmanRef();

    /// <summary>The explanation in the UI language, or null if there is none.</summary>
    public static string? For(string id)
    {
        if (!All.TryGetValue(id, out var t)) return null;
        var text = Loc.IsHebrew && t.TryGetValue("he", out var he) ? he : t["en"];
        return ZmanRef().Replace(text, m => ZmanCatalog.ById.TryGetValue(m.Groups[1].Value, out var z) ? $"\"{z.Name}\"" : m.Value);
    }
}
