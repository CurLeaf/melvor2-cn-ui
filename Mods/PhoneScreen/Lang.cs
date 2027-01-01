using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Godot;

namespace PhoneScreen;

/// <summary>
/// The Phone Screen's words, always Simplified Chinese (Text.cs). English is only the internal key used to look up
/// the Chinese text; there is no English fallback shown: a missing entry is logged once and shown as a neutral
/// placeholder. The game's own names (items, skills, monsters, areas) stay as the game writes them.
/// </summary>
internal static class Zh
{
    public const string MissingText = "（缺少文案）";
    static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("zh-CN");
    static readonly Dictionary<string, string> s_text = Build();
    static readonly Dictionary<string, string> s_skills = BuildSkills();
    static readonly HashSet<string> s_told = new(StringComparer.Ordinal);

    static string Missing(string what)
    {
        if (s_told.Add(what))
        {
            try { GD.PushWarning("手机屏幕文案：" + what); } catch { }
        }
        return MissingText;
    }

    /// <summary>The built-in Chinese text for a key, or a neutral placeholder when the entry is missing.</summary>
    public static string T(string en) =>
        s_text.TryGetValue(en, out string? text) && text.Length > 0 ? text : Missing($"\"{en}\": 缺少文案");

    /// <summary>A sentence with places: {0}, {1} (see the Text.cs tables).</summary>
    public static string F(string en, params object?[] args)
    {
        string text = T(en);
        if (ReferenceEquals(text, MissingText)) return text;
        try { return string.Format(Culture, text, args); }
        catch (FormatException)
        {
            return Missing($"\"{en}\": 占位符格式无法填充");
        }
    }

    /// <summary>A skill name ("Woodcutting") in Chinese.</summary>
    public static string Skill(string en) =>
        s_skills.TryGetValue(en, out string? text) && text.Length > 0 ? text : Missing($"技能 \"{en}\": 缺少文案");

    /// <summary>A Farming plot's name ("Plot 1" -> "地块 1"), the other names as the game writes them.</summary>
    public static string PlotName(string en)
    {
        if (!en.StartsWith("Plot ", StringComparison.Ordinal) || !int.TryParse(en[5..], out _)) return en;
        return "地块 " + en[5..];
    }

    static readonly Regex Place = new(@"\{([A-Za-z_][A-Za-z0-9_]*|\d+)(:[^{}]*)?\}", RegexOptions.CultureInvariant);

    /// <summary>Fills a shared Targets sentence with named places ("{item}", "{amount:N0}").</summary>
    public static string SayTargets(string id, (string Name, object? Value)[] args)
    {
        string text = T(id);
        if (ReferenceEquals(text, MissingText)) return text;
        if (args.Length == 0) return text;
        return Place.Replace(text, m =>
        {
            string name = m.Groups[1].Value;
            foreach ((string Name, object? Value) a in args)
            {
                if (a.Name != name) continue;
                string format = m.Groups[2].Success ? m.Groups[2].Value[1..] : "";
                return a.Value switch
                {
                    null => "",
                    double d when format == "" => d.ToString(d == Math.Floor(d) ? "N0" : "0.#", Culture),
                    IFormattable f => f.ToString(format == "" ? null : format, Culture),
                    _ => a.Value.ToString() ?? "",
                };
            }
            return m.Value;
        });
    }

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
