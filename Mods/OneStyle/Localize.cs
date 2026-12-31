using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace OneStyle;

/// <summary>
/// The mod's own UI text in Simplified Chinese (zh-CN), when the game is in a Chinese locale. The key is the exact
/// English text the code writes; anything missing or mistyped falls back to the English. The game's own names (items,
/// skills, monsters, areas, stances) stay as the game writes them: with the game in Chinese they are already Chinese.
/// </summary>
public static class Localize
{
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

    /// <summary>True when the game is in a Simplified or Traditional Chinese locale.</summary>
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

    /// <summary>One UI text, Chinese when available in a Chinese locale else the English.</summary>
    public static string T(string en)
    {
        if (!IsChinese) return en;
        return Zh.TryGetValue(en, out string? text) ? text : en;
    }

    /// <summary>A sentence with {0}-style places (translated first, then filled).</summary>
    public static string F(string en, params object?[] args)
    {
        string text = T(en);
        try { return string.Format(CultureInfo.CurrentCulture, text, args); }
        catch (FormatException) { return string.Format(CultureInfo.CurrentCulture, en, args); }
    }

    /// <summary>The window theme with a Chinese fallback font, so CJK text is never drawn as missing glyphs.</summary>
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

    /// <summary>All English keys with a Chinese text (for tests and review).</summary>
    public static IEnumerable<string> Keys => Zh.Keys;

    /// <summary>A Chinese text by its English key, for tests.</summary>
    public static bool TryZh(string en, out string text) => Zh.TryGetValue(en, out text!);

    internal static readonly Dictionary<string, string> Zh = new(StringComparer.Ordinal)
    {
        // ---- class / style / tier names
        ["Melee"] = "近战",
        ["Ranged"] = "远程",
        ["Magic"] = "魔法",
        ["Off"] = "关闭",
        ["Recruit"] = "新兵",
        ["Squire"] = "侍从",
        ["Vanguard"] = "先锋",
        ["Champion"] = "冠军",
        ["Warlord"] = "督军",
        ["Juggernaut"] = "巨神",
        ["Novice"] = "新手",
        ["Scout"] = "斥候",
        ["Hunter"] = "猎人",
        ["Sharpshooter"] = "神射手",
        ["Deadeye"] = "鹰眼",
        ["Horizon Walker"] = "地平线行者",
        ["Initiate"] = "入门者",
        ["Apprentice"] = "学徒",
        ["Adept"] = "熟练者",
        ["Arcanist"] = "奥术师",
        ["Archmage"] = "大法师",
        ["Archon"] = "执政官",
        ["Attack / Strength"] = "攻击 / 力量",
        ["Attack"] = "攻击",
        ["Strength"] = "力量",
        ["Defence"] = "防御",
        ["Hitpoints"] = "生命值",

        // ---- perks
        ["+3% max hit with melee"] = "近战最大命中 +3%",
        ["+4% minimum hit (of the max hit) with melee"] = "近战最低命中 +4%（最大命中的 4%）",
        ["-5% monster respawn time"] = "怪物重生时间 -5%",
        ["+8% chance to keep ammo"] = "弹药保留几率 +8%",
        ["+4% accuracy with ranged"] = "远程精准值 +4%",
        ["-2% attack time with ranged"] = "远程攻击时间 -2%",
        ["+8% chance to keep runes"] = "符文保留几率 +8%",
        ["+4% accuracy with magic"] = "魔法精准值 +4%",
        ["+3% max hit with magic"] = "魔法最大命中 +3%",

        // ---- rarity and elite terms
        ["Normal"] = "普通",
        ["Rare"] = "稀有",
        ["Unique"] = "独特",
        ["Elites"] = "精英",
        ["Ember"] = "余烬",

        // ---- ClassWindow.cs
        ["ONE STYLE"] = "ONE STYLE",
        ["Play the whole game with one combat style. You can change it at any time."] = "用单一战斗风格游玩整个游戏。你可以随时更换。",
        ["Class"] = "职业",
        ["Settings"] = "设置",
        ["Close"] = "关闭",
        ["Swords, axes and maces. Attack and Strength carry you."] = "剑、斧和锤。攻击与力量助你前行。",
        ["Bows, crossbows and throwing weapons. Ranged carries you."] = "弓、弩和投掷武器。远程助你前行。",
        ["Staves and spells. Magic carries you."] = "法杖与法术。魔法助你前行。",
        ["The game as it is: every style counts."] = "原版游戏：所有风格都生效。",
        ["No class chosen: the game plays as usual. Pick Melee, Ranged or Magic above."] = "尚未选择职业：游戏照常进行。请在上方选择近战、远程或魔法。",
        ["Rare items rest for this character"] = "此角色的稀有物品已暂停",
        ["Highest tier reached."] = "已达最高阶位。",
        ["Now: "] = "当前：",
        ["Next tier: "] = "下一阶位：",
        ["No tier bonus yet: the first comes at level 20."] = "尚无阶位加成：第一个阶位在 20 级解锁。",
        ["What your class opens"] = "你的职业解锁",
        ["The combat triangle is off for your class: no penalty and no bonus against any monster."] = "你的职业关闭战斗三角：对任何怪物都无惩罚也无加成。",
        ["Equal footing"] = "平等立足",
        ["Earned: none yet."] = "已获得：暂无。",
        ["Earned: "] = "已获得：",
        ["Not working with this game version: "] = "无法在当前游戏版本使用：",
        ["No Uniques."] = "无独特怪物。",
        ["No Champions."] = "无冠军怪物。",
        ["Champion and Unique monsters"] = "冠军与独特怪物",
        ["Elites on"] = "启用精英",
        ["No death penalty while an elite lives"] = "精英存活时无死亡惩罚",
        ["How it works"] = "运作方式",
        ["Mark the monster I am fighting (+25% Unique chance)"] = "标记我正在战斗的怪物（独特几率 +25%）",
        ["Marked: "] = "已标记：",
        ["Last elites"] = "最近的精英",
        ["None yet."] = "暂无。",
        ["Your unique items"] = "你的独特物品",
        ["New drops:"] = "新掉落：",
        ["Make all rare items normal"] = "将所有稀有物品变为普通",
        ["Sell unlocked Magic items"] = "出售未锁定的魔法物品",
        ["Put rings 2-6 in the bank"] = "将戒指 2-6 放入仓库",
        ["Ring slots"] = "戒指栏位",
        ["Ring slots: "] = "戒指栏位：",
        ["Back to x1 (as the mod comes)"] = "恢复 x1（模组默认）",
        ["UNIQUE"] = "独特",
        ["CHAMPION"] = "冠军",
        [" (enraged)"] = "（狂暴）",
        ["Enraged!"] = "狂暴!",
        ["A Champion: tougher, stronger and with better loot."] = "冠军：更坚韧、更强，战利品更好。",
        ["Signature attack: "] = "专属攻击：",
        ["Hasted"] = "急速",
        ["Colossal"] = "巨像",
        ["Warded"] = "守护",
        ["Armoured"] = "重甲",
        ["Vampiric"] = "吸血",
        ["Enraging"] = "激怒",
        ["Hasted: attacks 12 to 18% faster."] = "急速：攻击速度提高 12% 至 18%。",
        ["Colossal: +25% hit points and +10% damage, but 10% slower."] = "巨像：生命值 +25%、伤害 +10%，但速度慢 10%。",
        ["Warded: a ward that takes the first 2 to 6 hits (each hit through it does less damage)."] = "守护：护盾可抵挡前 2 至 6 次攻击（穿过护盾的攻击伤害更低）。",
        ["Armoured: takes 18% less damage."] = "重甲：受到的伤害减少 18%。",
        ["Vampiric: heals 10% of the damage it deals (at most 2.5% of its hit points a hit), fading away between 25 and 45 seconds."] = "吸血：回复造成伤害的 10%（单次最多为自身生命值的 2.5%），在 25 至 45 秒间消退。",
        ["Enraging: below 40% hit points it deals 20% more damage and attacks 10% faster."] = "激怒：生命值低于 40% 时伤害 +20%，攻击速度 +10%。",
        ["This monster as a Champion and as a Unique, and what they drop."] = "此怪物作为冠军和独特形态，以及它们的掉落。",
        ["This monster has no Champion or Unique version (it has no picture in the game yet)."] = "此怪物没有冠军或独特版本（游戏里还没有它的图片）。",
        ["Your normal fight."] = "你的普通战斗。",
        ["Two random affixes from:"] = "随机两个词缀，从：",
        ["One random affix from:"] = "随机一个词缀，从：",
        ["5 more loot rolls"] = "额外 5 次战利品掷取",
        ["2 more loot rolls"] = "额外 2 次战利品掷取",
        ["gold from its hit points"] = "按生命值计算的金币",
        // ---- fallback entries added in later passes
    };
}
