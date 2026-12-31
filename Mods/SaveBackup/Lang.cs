using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace SaveBackup;

/// <summary>
/// Simplified Chinese (zh-CN) for Save BackUp's log messages. The key is the English text exactly as the code
/// writes it; English is the fallback for anything missing. The mod has no window; path and error messages keep
/// the original file and folder names. Chinese is shown when the game's locale is Simplified or Traditional Chinese.
/// </summary>
public static class Lang
{
    /// <summary>Tests can force a locale; null reads the game's own locale.</summary>
    static string? s_locale;

    static string Locale
    {
        get
        {
            if (s_locale != null) return s_locale;
            try { return TranslationServer.GetLocale() ?? ""; }
            catch { return ""; }
        }
    }

    /// <summary>The game's locale is Simplified or Traditional Chinese.</summary>
    public static bool IsChinese
    {
        get
        {
            string l = Locale.Replace('-', '_').ToLowerInvariant();
            return l.StartsWith("zh");
        }
    }

    /// <summary>For tests: force a locale, or null to read the game's own.</summary>
    public static void SetLocale(string? locale) => s_locale = locale;

    public static readonly Dictionary<string, string> Zh = new(StringComparer.Ordinal)
    {
        ["The backup failed: {0}"] = "备份失败：{0}",
        ["There are no saves to back up."] = "没有可备份的存档。",
        ["The saves have not changed since the last backup ({0})."] = "自上次备份（{0}）以来存档没有变化。",
        ["{0} save file(s) backed up to {1}"] = "已备份 {0} 个存档文件到 {1}",
    };

    public static string T(string en) => IsChinese && Zh.TryGetValue(en, out string? text) ? text : en;

    public static string F(string en, params object?[] args)
    {
        string text = T(en);
        try { return string.Format(CultureInfo.InvariantCulture, text, args); }
        catch (FormatException) { return string.Format(CultureInfo.InvariantCulture, en, args); }
    }
}
