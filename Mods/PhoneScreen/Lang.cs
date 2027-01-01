using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace PhoneScreen;

/// <summary>
/// The Phone Screen's words, shown only in Simplified Chinese: zh-CN from Text.cs, or lang/zh-CN.json when it is next
/// to the mod. English is only the internal key and the last-resort fallback for a missing entry, so an incomplete
/// table never breaks the page or the window. The game's own names (items, skills, monsters, areas) stay as the game
/// writes them.
/// </summary>
internal static class Zh
{
    public const string Code = "zh-CN";
    public const string Name = "简体中文";

    static readonly Dictionary<string, string> s_text = Build();
    static readonly Dictionary<string, string> s_skills = BuildSkills();
    static Dictionary<string, string>? s_packed;

    /// <summary>The mod's folder (set when it loads).</summary>
    public static string Dir = "";
    /// <summary>True when the folder holds lang/zh-CN.json: the page and window use that file.</summary>
    public static bool Packed => s_packed != null;

    /// <summary>Always true: the page and window are fixed to Simplified Chinese.</summary>
    public static bool On = true;

    /// <summary>Loads lang/zh-CN.json when present beside the built-in table; ignores the game language and language.txt.</summary>
    public static void Load()
    {
        s_packed = null;
        string json = System.IO.Path.Combine(Dir, "lang", Code + ".json");
        if (System.IO.File.Exists(json))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(json));
                if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    var p = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (var e in doc.RootElement.EnumerateObject())
                        if (!e.Name.StartsWith("_") && e.Value.ValueKind == System.Text.Json.JsonValueKind.String) p[e.Name] = e.Value.GetString() ?? "";
                    s_packed = p;
                }
            }
            catch (Exception) { s_packed = null; }
        }
        On = true;
    }

    /// <summary>The fixed language code ("zh-CN").</summary>
    public static string CodeNow => Code;

    /// <summary>The fixed language code for the page and other mods ("zh-CN").</summary>
    public static string Pick => Code;

    /// <summary>Kept for compatibility: Chinese cannot be switched off any more.</summary>
    public static void Choose(bool on)
    {
        On = true;
    }

    /// <summary>The Chinese text, or the given English key when the table has no entry.</summary>
    public static string T(string en) => Src().TryGetValue(en, out string? text) ? text : en;

    /// <summary>A sentence with places: {0}, {1} (see the Text.cs tables).</summary>
    public static string F(string en, params object?[] args) => string.Format(CultureInfo.InvariantCulture, T(en), args);

    /// <summary>A skill name ("Woodcutting") in Chinese.</summary>
    public static string Skill(string en) => s_skills.TryGetValue(en, out string? text) ? text : en;

    /// <summary>A Farming plot's name ("Plot 1" -> "地块 1"), the other names as the game writes them.</summary>
    public static string PlotName(string en)
    {
        if (!en.StartsWith("Plot ", StringComparison.Ordinal) || !int.TryParse(en[5..], out _)) return en;
        return "地块 " + en[5..];
    }

    static Dictionary<string, string> Src() => s_packed ?? s_text;

    static Dictionary<string, string> Build()
    {
        var t = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in Text.Table) if (pair.Value is { Length: > 0 }) t[pair.Key] = pair.Value;
        return t;
    }

    static Dictionary<string, string> BuildSkills()
    {
        var t = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in Text.Skills) if (pair.Value is { Length: > 0 }) t[pair.Key] = pair.Value;
        return t;
    }

    /// <summary>The only language offered: Simplified Chinese.</summary>
    public static List<(string Code, string Name)> Languages()
        => new List<(string, string)> { (Code, Name) };

    /// <summary>Kept for compatibility: any requested code is ignored and Chinese stays.</summary>
    public static bool Use(string code)
    {
        On = true;
        return true;
    }

    /// <summary>
    /// The Phone Screen window's theme with Chinese fonts that draw the whole table (the game's own font has letters
    /// only): Chinese falls back to a system font, then to whole-table fonts.
    /// </summary>
    public static Theme ThemeFor(Theme theme)
    {
        try
        {
            Font? game = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
            string[] first = { "Noto Sans CJK SC", "Noto Sans SC", "Source Han Sans SC", "WenQuanYi Micro Hei", "WenQuanYi Zen Hei", "Droid Sans Fallback", "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "SimHei", "SimSun" };
            string[] later = { "Noto Sans SC", "Microsoft YaHei", "PingFang SC", "WenQuanYi Micro Hei", "SimHei", "SimSun", "Arial Unicode MS" };
            var fallbacks = new Godot.Collections.Array<Font>();
            if (game != null) fallbacks.Add(game);
            fallbacks.Add(new SystemFont { FontNames = first });
            foreach (string f in later) fallbacks.Add(new SystemFont { FontNames = new[] { f } });
            var font = new FontVariation { BaseFont = game, Fallbacks = fallbacks };
            var copy = (Theme)theme.Duplicate();
            copy.DefaultFont = font;
            return copy;
        }
        catch (Exception) { return theme; }
    }
}
