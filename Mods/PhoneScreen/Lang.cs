using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace PhoneScreen;

/// <summary>
/// The Phone Screen's words in the player's language: Simplified Chinese (zh-CN) from Text.cs, or another language
/// file in lang/ next to the mod when the Action Queue reads those. English is the key and the fallback for anything
/// missing or wrong, so an older or partial table never breaks the page or the window. The game's own names (items,
/// skills, monsters, areas) stay as the game writes them.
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

    /// <summary>False: English (as the player asked for it).</summary>
    public static bool On = true;

    static string ChoiceFile => System.IO.Path.Combine(Dir, "language.txt");

    /// <summary>Reads language.txt, or lang/zh-CN.json when the mod comes with the language files.</summary>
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
        if (!System.IO.File.Exists(ChoiceFile))
        {
            try { On = (TranslationServer.GetLocale() ?? "").Replace('-', '_').ToLowerInvariant().StartsWith("zh"); }
            catch { On = false; }
            if (On && !System.IO.File.Exists(json)) On = true;
            return;
        }
        try { On = System.IO.File.ReadAllText(ChoiceFile).Trim().StartsWith("zh", StringComparison.OrdinalIgnoreCase); }
        catch { On = false; }
    }

    /// <summary>The chosen language ("zh-CN" or "en"); the language files see the choice too.</summary>
    public static string CodeNow => On ? Code : "en";

    /// <summary>"zh-CN" for the language files, or "" when this mod is shown in English.</summary>
    public static string Pick => On ? Code : "";

    /// <summary>Turns Chinese on or off and keeps the choice for this mod (language.txt).</summary>
    public static void Choose(bool on)
    {
        On = on;
        try { System.IO.File.WriteAllText(ChoiceFile, on ? Code : "en"); } catch (Exception) { }
    }

    /// <summary>The text in the player's language, or the English given when there is no translation.</summary>
    public static string T(string en) => On && Src().TryGetValue(en, out string? text) ? text : en;

    /// <summary>A sentence with places: {0}, {1} (see the Text.cs tables).</summary>
    public static string F(string en, params object?[] args) => string.Format(CultureInfo.InvariantCulture, T(en), args);

    /// <summary>A skill name ("Woodcutting") in Chinese.</summary>
    public static string Skill(string en) => On && s_skills.TryGetValue(en, out string? text) ? text : en;

    /// <summary>A Farming plot's name ("Plot 1" -> "地块 1"), the other names as the game writes them.</summary>
    public static string PlotName(string en)
    {
        if (!On || !en.StartsWith("Plot ", StringComparison.Ordinal) || !int.TryParse(en[5..], out _)) return en;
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

    /// <summary>
    /// The languages the Phone Screen window offers: the files next to the mod (lang/*.json) when there are any, plus
    /// English and Chinese.
    /// </summary>
    public static List<(string Code, string Name)> Languages()
    {
        var all = new List<(string Code, string Name)> { ("en", "English") };
        try
        {
            string dir = System.IO.Path.Combine(Dir, "lang");
            if (System.IO.Directory.Exists(dir))
            {
                foreach (string file in System.IO.Directory.GetFiles(dir, "*.json"))
                {
                    string code = System.IO.Path.GetFileNameWithoutExtension(file);
                    if (code.Equals("en", StringComparison.OrdinalIgnoreCase)) continue;
                    string name = code;
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(file));
                        if (doc.RootElement.TryGetProperty("_meta", out var meta) && meta.TryGetProperty("name", out var nm) && nm.ValueKind == System.Text.Json.JsonValueKind.String) name = nm.GetString() ?? code;
                    }
                    catch (Exception) { }
                    if (all.TrueForAll(l => l.Code != code)) all.Add((code, name));
                }
            }
        }
        catch (Exception) { }
        if (all.TrueForAll(l => l.Code != Code)) all.Add((Code, Name));
        return all;
    }

    /// <summary>Chooses the language shown: English, Chinese (from the table), or another language file through Action Queue's Lang.</summary>
    public static bool Use(string code)
    {
        if (code == "en" || code == "") { On = false; return true; }
        if (code == Code && !Packed) { On = true; return true; }
        if (code == Code) { On = true; return true; }
        // (a language file next to the mod: the Action Queue knows how to read those)
        Type? queue = LangType();
        try
        {
            object?[] args = { code, null };
            if (queue != null && queue.GetMethod("Choose", new[] { typeof(string), typeof(string).MakeByRefType() })?.Invoke(null, args) is true) return true;
        }
        catch (Exception) { }
        return false;
    }

    static Type? LangType()
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            if (a.GetName().Name == "ActionQueue") return a.GetType("ActionQueue.Lang");
        return null;
    }

    /// <summary>
    /// The Phone Screen window's theme with Chinese fonts that draw the whole table (the game's own font has letters
    /// only): English stays in the game's font first; Chinese falls back to a system font, then to whole-table fonts.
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
