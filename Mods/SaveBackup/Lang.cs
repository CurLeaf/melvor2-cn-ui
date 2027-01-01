using System;
using System.Collections.Generic;
using System.Globalization;

namespace SaveBackup;

/// <summary>
/// Simplified Chinese (zh-CN) for Save BackUp's log messages. The key is the English text exactly as the code
/// writes it; English is only the fallback for a missing entry. The mod has no window; path and error messages keep
/// the original file and folder names. Messages are always shown in Simplified Chinese.
/// </summary>
public static class Lang
{
    /// <summary>Always true: messages are fixed to Simplified Chinese.</summary>
    public static bool IsChinese => true;

    /// <summary>Kept for callers and old tests; the language no longer changes.</summary>
    public static void SetLocale(string? locale) { }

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
