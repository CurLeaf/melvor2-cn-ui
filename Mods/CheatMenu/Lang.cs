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
    static readonly HashSet<string> s_told = new(StringComparer.Ordinal);

    static readonly string[] Fonts =
    {
        "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC",
    };

    static string Missing(string what)
    {
        if (s_told.Add(what))
        {
            try { GD.PushWarning("修改器菜单文案：" + what); } catch { }
        }
        return MissingText;
    }

    /// <summary>The Chinese text for a key, or a neutral placeholder when the entry is missing.</summary>
    public static string T(string english) =>
        ZhCn.Text.TryGetValue(english, out string? text) && text.Length > 0 ? text : Missing($"\"{english}\": 缺少文案");

    /// <summary>A format string in Chinese, filled in ("{0} of {1} items shown").</summary>
    public static string F(string englishFormat, params object[] args)
    {
        string text = T(englishFormat);
        if (ReferenceEquals(text, MissingText)) return text;
        try { return string.Format(Culture, text, args); }
        catch (FormatException)
        {
            return Missing($"\"{englishFormat}\": 占位符格式无法填充");
        }
    }

    /// <summary>A skill's Chinese name.</summary>
    public static string Skill(string english) =>
        ZhCn.Skills.TryGetValue(english, out string? text) && text.Length > 0 ? text : Missing($"技能 \"{english}\": 缺少文案");

    /// <summary>The Chinese name of a setting.</summary>
    public static string Name(Feature f) =>
        f.Skill == null ? T(f.En) : F(f.Column == "xp" ? "{0} XP" : "{0} speed", Skill(f.Skill));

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
