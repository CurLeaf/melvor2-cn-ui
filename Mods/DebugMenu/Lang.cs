using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace DebugMenuMod;

/// <summary>
/// Simplified Chinese (zh-CN) for the Debug Menu mod's own messages and for the game's hidden DebugPopup window.
/// The key is the English text exactly as the code or the DebugPopup scene writes it; English is the fallback for
/// anything missing. Game names (items, skills, monsters...) come from the game's own localisation and stay as
/// written. Chinese is shown when the game's locale is Simplified or Traditional Chinese.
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
        // ---- DebugMenuMod.cs: title, readiness and errors
        ["Debug Menu"] = "调试菜单",
        ["Ready. Press {0} while a character is open."] = "已就绪。打开角色后按 {0}。",
        ["Debug Menu: open a character first (the menu does not work on the main menu)."] = "调试菜单：请先打开一个角色（主菜单下菜单不可用）。",
        ["The debug menu was not found in the scene (the game may have been updated)."] = "场景中未找到调试菜单（游戏可能已更新）。",
        ["The debug menu is connected to the game."] = "调试菜单已连接到游戏。",

        // ---- The game's DebugPopup scene (exact texts from debug_menu.tscn)
        ["Quantity:"] = "数量：",
        ["Add All Items"] = "添加全部物品",
        ["Item: "] = "物品：",
        ["Add Item"] = "添加物品",
        ["Clear Items"] = "清空物品",
        ["Add All Currencies"] = "添加全部货币",
        ["Currency:"] = "货币：",
        ["Add Currency"] = "添加货币",
        ["Clear All Currencies"] = "清空所有货币",
        ["Level: "] = "等级：",
        ["Set All Levels"] = "设置所有等级",
        ["Max All Levels"] = "所有等级升到最高",
        ["Reset Levels"] = "重置等级",
        ["Select Entity: "] = "选择实体：",
        ["Quantity: "] = "数量：",
        ["Add XP"] = "添加经验",
        ["Set Level"] = "设置等级",
        ["Disable XP Gain"] = "禁用经验获取",
        ["Disable Passive Skill Ticking"] = "禁用被动技能计时",
        ["Set Time (24hr)"] = "设置时间（24 小时制）",
        ["Set Time"] = "设置时间",
        ["Time to run:"] = "运行时长：",
        ["hours"] = "小时",
        ["Run Offline Time"] = "运行离线时间",
        ["MSAA 2D"] = "2D 多重采样抗锯齿",
        ["Disabled"] = "禁用",
        ["2x"] = "2x",
        ["4x"] = "4x",
        ["8x"] = "8x",
        ["Default Texture Filter"] = "默认纹理过滤",
        ["Nearest"] = "最近邻",
        ["Linear"] = "线性",
        ["Linear Mipmap"] = "线性多级渐远",
        ["Nearest Mipmap"] = "最近邻多级渐远",
        ["Set Language"] = "设置语言",
        ["English"] = "英语",
        ["French"] = "法语",
        ["Add All Enemy Kills"] = "添加全部敌人击杀",
        ["Enemy: "] = "敌人：",
        ["Add Enemy Kill"] = "添加敌人击杀",
        ["Add All Dungeon Completions"] = "添加全部地下城通关",
        ["Dungon: "] = "地下城：",
        ["Add Dungeon Completion"] = "添加地下城通关",
        ["Add All Slayer Master Task Completions"] = "添加全部屠杀者导师任务完成次数",
        ["Slayer Master: "] = "屠杀者导师：",
        ["Add Slayer Master Task Completion"] = "添加屠杀者导师任务完成次数",
        ["Enable Steam Cloud"] = "启用 Steam 云存档",
        ["Toggle Onboarding"] = "切换新手引导",
        ["Complete All Quests"] = "完成所有任务",
        ["Quest: "] = "任务：",
        ["Complete Quest"] = "完成任务",
        ["Run Garbage Collector"] = "运行垃圾回收器",
        ["Resource Cache Status"] = "资源缓存状态",
        ["Path: "] = "路径：",
        ["res://..."] = "res://...",
        ["Exists: "] = "存在：",
        ["False"] = "否",
        ["Is Cached:"] = "已缓存：",
        ["Refresh"] = "刷新",
        ["node_count"] = "节点数",
        ["nodes"] = "个节点",
    };

    /// <summary>The text in the active language (English when it has no translation).</summary>
    public static string T(string en) => IsChinese && Zh.TryGetValue(en, out string? text) ? text : en;

    /// <summary>A format string in the active language, filled in; English when the translation is missing.</summary>
    public static string F(string en, params object?[] args)
    {
        string text = T(en);
        try { return string.Format(CultureInfo.InvariantCulture, text, args); }
        catch (FormatException) { return string.Format(CultureInfo.InvariantCulture, en, args); }
    }

    /// <summary>The theme with a Chinese fallback font so CJK glyphs are never missing.</summary>
    public static Theme ThemeFor(Theme theme)
    {
        if (!IsChinese) return theme;
        try
        {
            string[] fonts = { "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC", "WenQuanYi Micro Hei", "Source Han Sans SC", "SimHei" };
            Font? game = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
            var system = new SystemFont { FontNames = fonts };
            var font = new FontVariation { BaseFont = game, Fallbacks = new Godot.Collections.Array<Font> { system } };
            var copy = (Theme)theme.Duplicate();
            copy.DefaultFont = font;
            return copy;
        }
        catch { return theme; }
    }
}
