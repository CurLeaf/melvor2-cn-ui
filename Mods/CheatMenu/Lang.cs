using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace CheatMenu;

/// <summary>One language of the window: its texts, its skill names, the fonts it needs, its writing direction.</summary>
public sealed record Language(
    string Code, string Name, Dictionary<string, string> Text, Dictionary<string, string> Skills,
    string[] Fonts, bool RightToLeft = false);

/// <summary>
/// The language of the Cheat Menu window, shown only in Simplified Chinese. The English text is the internal key:
/// <see cref="T"/> looks it up in the Simplified Chinese table and only falls back to English if an entry is missing.
/// Text with numbers or names in it is a whole format string ("{0} of {1} items shown"), so Chinese can put the
/// words in its own order. The window ignores the game's language, language.txt and any old choice.
/// </summary>
public static class Lang
{
    public const string Auto = "auto", English = "en", ChineseTraditional = "zh-TW", ChineseSimplified = "zh-CN",
        Spanish = "es", French = "fr", Arabic = "ar", Hindi = "hi";

    /// <summary>Every language the window has, in the order of the list, with its name in its own language.</summary>
    public static readonly Language[] Languages =
    {
        new(English, "English", new(), new(), Array.Empty<string>()),
        new(ChineseSimplified, "简体中文", ZhCn.Text, ZhCn.Skills,
            new[] { "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC" }),
        new(ChineseTraditional, "繁體中文", ZhTw.Text, ZhTw.Skills,
            new[] { "Microsoft JhengHei UI", "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC", "Noto Sans TC" }),
        new(Spanish, "Español", Es.Text, Es.Skills, Array.Empty<string>()),
        new(French, "Français", Fr.Text, Fr.Skills, Array.Empty<string>()),
        new(Arabic, "العربية", Ar.Text, Ar.Skills,
            new[] { "Segoe UI", "Tahoma", "Arial", "Noto Sans Arabic", "Noto Naskh Arabic" }, RightToLeft: true),
        new(Hindi, "हिन्दी", Hi.Text, Hi.Skills, new[] { "Nirmala UI", "Mangal", "Noto Sans Devanagari" }),
    };

    /// <summary>The choices in the order of the list in the window: Auto first, then every language.</summary>
    public static readonly (string Code, string Name)[] Choices =
        new[] { (Auto, "Auto") }.Concat(Languages.Select(l => (l.Code, l.Name))).ToArray();

    public static string Dir = "";

    /// <summary>Kept for callers and tests: the choice is always Simplified Chinese.</summary>
    public static string Choice => ChineseSimplified;

    /// <summary>The language the window is shown in right now: always Simplified Chinese.</summary>
    public static string Active => ChineseSimplified;

    /// <summary>The window's language for a game locale: the same language when the window has it, else English.</summary>
    public static string FromGame(string locale)
    {
        string l = locale.Replace('-', '_').ToLowerInvariant();
        if (l.StartsWith("zh"))
            return l.Contains("tw") || l.Contains("hk") || l.Contains("mo") || l.Contains("hant") ? ChineseTraditional : ChineseSimplified;
        foreach (Language language in Languages)
            if (l == language.Code || l.StartsWith(language.Code + "_")) return language.Code;
        return English;
    }

    public static Language Current => Languages.First(l => l.Code == ChineseSimplified);

    public static void Set(string code)
    {
        // (the window is fixed to Simplified Chinese; the request is ignored)
    }

    /// <summary>The text in the active language (the English text when it has no translation).</summary>
    public static string T(string english) =>
        Current.Text.TryGetValue(english, out string? text) ? text : english;

    /// <summary>A format string in the active language, filled in ("{0} of {1} items shown").</summary>
    public static string F(string englishFormat, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, T(englishFormat), args);

    /// <summary>A skill's name ("Woodcutting") in the active language.</summary>
    public static string Skill(string english) =>
        Current.Skills.TryGetValue(english, out string? text) ? text : english;

    /// <summary>The name of a setting in the active language.</summary>
    public static string Name(Feature f) =>
        f.Skill == null ? T(f.En) : F(f.Column == "xp" ? "{0} XP" : "{0} speed", Skill(f.Skill));

    /// <summary>True while the active language is written from right to left (Arabic).</summary>
    public static bool RightToLeft => Current.RightToLeft;

    /// <summary>
    /// The window's theme for the active language. Scripts the game's own font does not have (Chinese, Arabic,
    /// Devanagari) get the right system fonts first: left to itself, Windows may pick one that draws them wrongly
    /// (a mainland Chinese font for Traditional characters, for example). The game's font stays the first choice
    /// for everything else.
    /// </summary>
    public static Theme ThemeFor(Theme theme)
    {
        string[] names = Current.Fonts;
        if (names.Length == 0) return theme;
        try
        {
            Font? game = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
            var system = new SystemFont { FontNames = names };
            var font = new FontVariation { BaseFont = game, Fallbacks = new Godot.Collections.Array<Font> { system } };
            var copy = (Theme)theme.Duplicate();
            copy.DefaultFont = font;
            return copy;
        }
        catch { return theme; }
    }

    /// <summary>For tests: the English keys every translation must have (the Traditional Chinese table, which is complete).</summary>
    public static IEnumerable<string> Keys => ZhTw.Text.Keys;
}
