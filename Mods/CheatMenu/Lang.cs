using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace CheatMenu;

/// <summary>
/// The Cheat Menu's words, always Simplified Chinese. The English text is only the internal key used to look it up
/// in <see cref="ZhCn.Text"/>; there is no English fallback shown: a missing entry is logged once and shown as a
/// neutral placeholder instead. Text with numbers or names in it is a whole format string ("{0} of {1} items shown"),
/// so Chinese can put the words in its own order.
/// </summary>
public static class Lang
{
    public const string MissingText = "（缺少文案）";
    static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("zh-CN");
    static readonly string[] Fonts =
    {
        "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC",
    };

    /// <summary>The Chinese text for a key; text already written in Chinese (the new menu) is returned as is.</summary>
    public static string T(string english) =>
        ZhCn.Text.TryGetValue(english, out string? text) && text.Length > 0 ? text : english;

    /// <summary>A format string in Chinese, filled in ("{0} of {1} items shown").</summary>
    public static string F(string englishFormat, params object[] args)
    {
        string text = T(englishFormat);
        try { return string.Format(Culture, text, args); }
        catch (FormatException)
        {
            return text;
        }
    }

    /// <summary>A skill's Chinese name.</summary>
    public static string Skill(string english) =>
        ZhCn.Skills.TryGetValue(english, out string? text) && text.Length > 0 ? text : english;

    /// <summary>The Chinese name of a setting.</summary>
    public static string Name(Feature f) => T(f.En);

    /// <summary>
    /// The window's theme: the game's font stays first, with Simplified Chinese system fonts as fallbacks so CJK
    /// glyphs are drawn correctly on every platform.
    /// </summary>
    public static Theme ThemeFor(Theme theme)
    {
        try
        {
            Font? game = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
            var system = new SystemFont { FontNames = Fonts };
            var font = new FontVariation { BaseFont = game, Fallbacks = new Godot.Collections.Array<Font> { system } };
            var copy = (Theme)theme.Duplicate();
            copy.DefaultFont = font;
            return copy;
        }
        catch { return theme; }
    }
}
