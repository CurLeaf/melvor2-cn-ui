using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace CombatAdvisor;

/// <summary>
/// Simplified Chinese (zh-CN) for the Combat Advisor window, the monster card strips and the messages. The key is
/// the English text exactly as the code writes it; English is the fallback for anything missing. Names that come
/// from the game (items, skills, monsters, areas, stances, effects) stay as the game writes them: in Chinese they are
/// already Chinese. Chinese is shown when the game's locale is Simplified or Traditional Chinese.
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

    /// <summary>True when the game is in Simplified or Traditional Chinese.</summary>
    public static bool IsChinese
    {
        get
        {
            string l = Locale.Replace('-', '_').ToLowerInvariant();
            return l.StartsWith("zh");
        }
    }

    /// <summary>For tests: force a locale, or null to read the game's.</summary>
    public static void SetLocale(string? locale) => s_locale = locale;

    public static readonly Dictionary<string, string> Zh = new(StringComparer.Ordinal)
    {
        // ---- AdvisorMod.cs
        ["Ready. Open the combat area menu: each monster card shows the advisor's line."] = "已就绪。打开战斗区域菜单，每张怪物卡片都会显示战斗顾问的评估。",
        ["the area menu"] = "战斗区域菜单",
        ["the advisor window"] = "战斗顾问窗口",
        ["a monster card"] = "怪物卡片",
        ["Could not work out {0} (the advisor goes on): {1}"] = "无法算出 {0}（战斗顾问继续运行）：{1}",
        ["{0} in {1}"] = "{1} 的 {0}",
        ["Combat Advisor could not work this one out."] = "战斗顾问无法算出这一项。",

        // ---- common words
        ["Combat Advisor"] = "战斗顾问",
        ["Close"] = "关闭",
        ["Advisor"] = "顾问",
        ["Fists"] = "拳头",
        ["Food"] = "食物",
        ["Ammunition"] = "弹药",
        ["SAFE"] = "安全",
        ["RISKY"] = "有风险",
        ["DEADLY"] = "致命",
        ["UNKNOWN"] = "未知",
        ["for ever"] = "无限",

        // ---- AdvisorWindow.cs: building and header
        ["The game's combat was not found."] = "未找到游戏的战斗系统。",
        ["Working the fight out hit by hit (2,000 test kills)..."] = "正在逐击推演战斗（2,000 次测试击杀）……",
        ["KILLS PER HOUR"] = "每小时击杀",
        ["XP PER HOUR"] = "每小时经验",
        ["SUPPLIES"] = "补给",
        ["Combat Advisor  ·  {0}  ·  等级 {1}  ·  {2} 生命值"] = "战斗顾问  ·  {0}  ·  等级 {1}  ·  {2} 生命值",

        // ---- AdvisorWindow.cs: the verdict card
        ["\"Safe\": no single hit can take you from just above your auto-eat point to 0. Worked out from your gear, stance, food and every bonus you have now (prayers, potions, pets...). It is not a promise against bad luck."] = "“安全”：没有任何一次攻击能把你从略高于自动进食点直接打到 0。这是按你当前的装备、姿态、食物和所有加成（祝祭、药水、宠物……）算出的，但不能保证运气不好时绝不翻车。",
        ["Safe to leave running: its biggest hit ({0}) is smaller than your auto-eat point ({1} HP)."] = "可以放心挂机：它的最大一击（{0}）低于你的自动进食点（{1} 生命值）。",
        ["Safe to leave running: {0} cannot hurt you with this setup."] = "可以放心挂机：以当前配置，{0} 伤不到你。",
        ["Risky: one hit ({0}) can take you from just above your auto-eat point ({1} HP) to 0."] = "有风险：一次攻击（{0}）就能把你从略高于自动进食点（{1} 生命值）直接打到 0。",
        ["One hit ({0}) can take you from just above your auto-eat point ({1} HP) to 0."] = "一次攻击（{0}）就能把你从略高于自动进食点（{1} 生命值）直接打到 0。",
        ["Risky: in 2,000 test kills its special attacks and effects knocked you out at least once."] = "有风险：在 2,000 次测试击杀中，它的特殊攻击和效果至少击倒过你一次。",
        ["Risky: no food selected, and it hurts you. Nothing would heal you."] = "有风险：未选择食物，而它会对你造成伤害，没有任何东西能治疗你。",
        ["Risky: {0}"] = "有风险：{0}",
        ["Deadly: one hit ({0}) is more than all your HP ({1})."] = "致命：一次攻击（{0}）超过你的全部生命值（{1}）。",
        ["Not worked out: {0}"] = "未能算出：{0}",
        ["To make it safe: raise your auto-eat point above {0} HP, or bring its hit below {1} (Defence, armour, damage reduction)."] = "要让它安全：把自动进食点提高到 {0} 生命值以上，或把它的攻击降到 {1} 以下（防御、护甲、伤害减免）。",
        ["More HP, Defence, armour or damage reduction makes the rare bad streaks survivable."] = "提高生命值、防御、护甲或伤害减免，就能扛过罕见的连续坏运气。",
        ["Select food: auto-eat then heals you whenever your HP gets low."] = "选择食物：生命值偏低时，自动进食会为你治疗。",
        ["You need more than {0} max HP, or bring its hit below {1} (Defence, armour, damage reduction). To leave it running, its hit must stay below your auto-eat point ({2} HP)."] = "你需要高于 {0} 的最大生命值，或把它的攻击降到 {1} 以下（防御、护甲、伤害减免）。要放心挂机，它的攻击必须低于你的自动进食点（{2} 生命值）。",
        ["Its biggest hit: {0}"] = "它的最大一击：{0}",
        ["You auto-eat at: {0} HP"] = "自动进食点：{0} 生命值",
        ["Auto-eat: no food selected"] = "自动进食：未选择食物",
        ["Your max HP: {0}"] = "你的最大生命值：{0}",
        ["{0} more than your max HP"] = "比你的最大生命值高 {0}",
        ["{0} too much to leave running"] = "超出 {0}，无法挂机",
        ["{0} HP to spare"] = "剩余 {0} 生命值",

        // ---- AdvisorWindow.cs: setup bar and special attacks
        ["You fight with:"] = "你的战斗装备：",
        [" partly counted"] = " 部分计入",
        [" counted"] = " 已计入",
        ["no food selected"] = "未选择食物",
        ["Stance:"] = "姿态：",
        ["Your stance in the game."] = "你在游戏中的当前姿态。",
        ["Try it: only the numbers here change, never your stance in the game."] = "试算：只改变这里的数字，绝不会改变你在游戏中的姿态。",
        ["Preview only: these numbers are for {0}. Your stance in the game stays {1}."] = "仅为预览：这些数字对应 {0}。你在游戏中的姿态保持为 {1}。",
        ["Back to {0}"] = "返回 {0}",
        ["Counted in every number here, hit by hit."] = "已逐击计入这里的每个数字。",
        ["Counted in every number here, except: {0}."] = "已计入这里的每个数字，但不包括：{0}。",

        // ---- AdvisorWindow.cs: per-hour tiles and supplies
        ["kills per hour"] = "击杀/小时",
        ["One kill every {0} s"] = "每 {0} 秒击杀一只",
        ["No XP from this stance."] = "此姿态不提供经验。",
        ["{0} XP"] = "{0} 经验",
        ["{0}: {1} XP"] = "{0}：{1} 经验",
        ["{0} per hour"] = "每小时 {0}",
        ["used per hour"] = "每小时消耗",
        ["No food, ammunition or runes used."] = "不消耗食物、弹药或符文。",
        ["For:"] = "统计时长：",
        ["{0} h"] = "{0} 小时",
        ["+20% spare"] = "+20% 余量",
        ["Plan 20% more than the average, for unlucky streaks. The per-hour numbers stay the same."] = "按平均值多准备 20%，以应对连续坏运气。每小时数字保持不变。",
        ["{0}: need {1} for {2} h, you have {3}"] = "{0}：{2} 小时需要 {1}，你有 {3}",
        ["What you have lasts {0}."] = "你现有的可用 {0}。",
        ["{0} run out first: in {1}."] = "{0} 最先耗尽：{1}后。",
        ["{0} h {1} min"] = "{0} 小时 {1} 分钟",
        ["{0} min"] = "{0} 分钟",

        // ---- AdvisorWindow.cs: details
        ["Hide details"] = "隐藏详情",
        ["Show details"] = "显示详情",
        ["You hit {0}% of the time for {1}-{2} damage, one attack every {3} s. A kill takes {4} s, 3 s of it waiting for the next monster."] = "你 {0}% 的情况下命中，造成 {1}-{2} 伤害，每 {3} 秒攻击一次。每次击杀需 {4} 秒，其中 3 秒在等待下一只怪物。",
        ["{0} hits you {1}% of the time, at most {2} in one go."] = "{0} 有 {1}% 的概率命中你，单次最多造成 {2}。",
        ["Auto-eat: at {0} of {1} HP; each {2} heals {3}."] = "自动进食：生命值 {0}/{1} 时触发；每份{2}治疗 {3}。",
        ["Worked out by playing 2,000 kills hit by hit, special attacks and effects included."] = "通过逐击推演 2,000 次击杀得出，包含特殊攻击和效果。",
        ["Its biggest hit {0}, your max HP {1}, auto-eat at {2} HP."] = "它的最大一击 {0}，你的最大生命值 {1}，自动进食点 {2} 生命值。",
        ["From your gear, stance, food, levels and every bonus you have now (prayers, potions, pets...). Nothing in your game is changed."] = "依据你当前的装备、姿态、食物、等级和所有加成（祝祭、药水、宠物……）。不会改动你的游戏。",

        // ---- AdvisorWindow.cs: comparison table
        ["Monsters in {0}"] = "{0} 的怪物",
        ["Click one to see it"] = "点击一行查看详情",
        ["Monster"] = "怪物",
        ["Safety"] = "安全",
        ["Kills/h"] = "击杀/时",
        ["XP/h"] = " 经验/时",
        ["Food/h"] = "食物/时",
        ["Best safe XP"] = "最佳安全经验",

        // ---- Strip.cs
        ["every attack"] = "每次攻击",
        ["1 in {0} attacks"] = "每 {0} 次攻击中 1 次",
        ["{0}% of attacks"] = "{0}% 的攻击",
        ["{0}% damage"] = "{0}% 伤害",
        ["{0}% of your max hit"] = "你最大命中的 {0}%",
        ["damage"] = "伤害",
        ["no damage"] = "无伤害",
        ["1 hit of {0}"] = "1 击，{0}",
        ["{0} hits of {1}"] = "{0} 击，{1}",
        [", then "] = "，然后 ",
        ["gives you"] = "使获得",
        ["can cause"] = "可造成",
        ["{0} a hit"] = "每次命中 {0}",
        ["{0}, {1}: {2}"] = "{0}，{1}：{2}",
        [" (cannot miss)"] = "（无法闪避）",
        ["Combat Advisor: the fight worked out with your own gear, stance, food and bonuses."] = "战斗顾问：按你自己的装备、姿态、食物和加成推算战斗结果。",
        ["Combat Advisor: working it out..."] = "战斗顾问：正在计算……",
        ["kills/h"] = "击杀/时",
        ["food/h"] = "食物/时",
        ["food lasts {0}"] = "食物可用 {0}",
        ["{0} partly counted"] = "{0} 部分计入",
        ["{0} counted"] = "{0} 已计入",
        ["Your special attack {0} ({1}) is part of these numbers."] = "你的特殊攻击「{0}」（{1}）已计入这些数字。",
        ["Not counted: {0}."] = "未计入：{0}。",

        // ---- Forecast.cs
        ["{0}: the forecast failed: {1}"] = "{0}：预测失败：{1}",
        ["{0}: the kills could not be played out: {1}: {2} {3}"] = "{0}：无法推演击杀：{1}：{2} {3}",
        ["The advisor could not work this fight out."] = "战斗顾问无法算出这场战斗。",
        ["The advisor does not know {0} yet."] = "战斗顾问暂时还不会计算{0}。",
        ["One hit of {0} can do {1}: more than all your HP ({2})."] = "{0} 的一次攻击可造成 {1}：超过你的全部生命值（{2}）。",
        ["No food selected: this monster hurts you, and nothing heals you."] = "未选择食物：这只怪物会伤害你，而没有任何东西能治疗你。",
        ["No ammunition equipped."] = "未装备弹药。",
        ["It is too dark there to hit {0}: you need light (a lantern, glowing food...)."] = "那里太暗，无法命中 {0}：你需要光源（灯笼、发光食物……）。",
        ["You cannot hurt {0} fast enough to beat it."] = "你无法足够快地伤害 {0} 来击败它。",
        ["In {0} test kills, its special attacks and effects knocked you out at least once."] = "在 {0} 次测试击杀中，它的特殊攻击和效果至少击倒过你一次。",
        ["{0} cannot hurt you with this setup."] = "以当前配置，{0} 伤不到你。",
        ["Its biggest hit ({0}) is smaller than your auto-eat point ({1} HP)."] = "它的最大一击（{0}）低于你的自动进食点（{1} 生命值）。",
        ["The XP bonuses could not be read: {0}"] = "无法读取经验加成：{0}",

        // ---- messages from the fight model (Adventurers\Combat.cs) that the window shows in full
        ["It cannot be worn."] = "无法穿戴。",
        ["It is used up as it is worn; adventurers cannot use those yet."] = "穿戴时会消耗；冒险者暂时还不能使用这类物品。",
        ["Needs {0} {1} (the adventurer has {2})."] = "需要{0} {1}（冒险者当前为 {2}）。",
        ["Needs your {0} level {1}."] = "需要你的{0}达到 {1} 级。",
        ["You do not meet its requirements."] = "你不满足它的要求。",
        ["You have not unlocked {0} yet."] = "你尚未解锁 {0}。",
        ["{0}: {1}."] = "{0}：{1}。",
        ["The weapon cannot be used in that stance."] = "该武器无法在该姿态下使用。",
        ["Choose a spell to cast."] = "请选择一个要施放的魔法。",
        ["{0} is a special spell; adventurers cannot cast those yet."] = "{0} 是特殊魔法；冒险者暂时还不能施放。",
        ["{0} cannot cast {1} spells."] = "{0} 无法施放{1}魔法。",
        ["{0} has a special attack; adventurers cannot use those yet."] = "{0} 具有特殊攻击；冒险者暂时还不能使用。",
        ["{0} has a special attack the advisor does not know yet ({1})."] = "{0} 的特殊攻击战斗顾问暂时还不会计算（{1}）。",
        ["{0} is used up as it is worn; adventurers cannot use those yet."] = "{0} 穿戴时会消耗；冒险者暂时还不能使用。",
        ["The weapon needs ammunition."] = "该武器需要弹药。",
        ["This monster has no way of fighting the model knows."] = "这只怪物的战斗方式模型尚不认识。",
        ["Too dangerous: one hit of this monster can do {0} damage, and the adventurer only eats at {1} of {2} hitpoints. More Defence, Hitpoints or armour is needed."] = "太危险：这只怪物的一次攻击可造成 {0} 伤害，而冒险者只在 {1}/{2} 生命值时进食。需要更高的防御、生命值或护甲。",
        ["The adventurer cannot hurt this monster."] = "冒险者无法伤害这只怪物。",
        ["This monster hits back: the adventurer needs food."] = "这只怪物会反击：冒险者需要食物。",
        ["This monster hurts them: the adventurer needs food."] = "这只怪物会伤害冒险者：需要食物。",
        ["Out of food."] = "食物耗尽。",
        ["Too dangerous: {0} can knock them out. More Defence, Hitpoints or armour is needed."] = "太危险：{0} 能击倒冒险者。需要更高的防御、生命值或护甲。",
        ["You cannot hurt this monster."] = "你无法伤害这只怪物。",
        [" a hit"] = " 每次命中",
        ["{0}：{1}。"] = "{0}：{1}。",
        ["{0}：{1}"] = "{0}：{1}",
        // ---- Strip.SkillName (the combat skills as the game's Chinese names them)
        ["Hitpoints"] = "生命值",
        ["Attack"] = "攻击",
        ["Strength"] = "力量",
        ["Defence"] = "防御",
        ["Ranged"] = "远程",
        ["Magic"] = "魔法",
        // ---- Strip.Local: more messages from the fight model, and words around names
        ["Your weapon cannot {0}"] = "你的武器无法{0}",
        ["Your weapon needs {0}"] = "你的武器需要{0}",
        ["Needs {0} {1} (your level is {2})."] = "需要{0} {1}（你的等级为 {2}）。",
        ["{0}: too many effects at once (not yet)."] = "{0}：同时存在太多效果（暂不支持）。",
        ["Too dangerous: about {0}% of runs would fail (most often at {1}). More Defence, Hitpoints or armour is needed."] = "太危险：约 {0}% 的次数会失败（最常见于 {1}）。需要更高的防御、生命值或护甲。",
        ["Too dangerous: about {0}% of runs would end with everyone knocked out (most often by {1})."] = "太危险：约 {0}% 的次数会全员倒地（最常见于 {1}）。",
        ["This dungeon has a place the model does not know."] = "这座地下城有一处模型尚不认识的地点。",
        ["This dungeon has no monsters."] = "这座地下城没有怪物。",
        ["Monsters here hit back: the adventurer needs food."] = "这里的怪物会反击：需要食物。",
        ["Out of {0}."] = "{0}耗尽。",
        ["Out of ammunition."] = "弹药耗尽。",
        ["They cannot beat {0}."] = "他们无法击败 {0}。",
        ["The party cannot beat {0}."] = "队伍无法击败 {0}。",
        [" (not yet)"] = "（暂不支持）",
        [" on itself (not yet)"] = " 作用于自身（暂不支持）",
        [": its damage (not yet)"] = "：其伤害（暂不支持）",
        [" interrupts turns (not yet)"] = " 会打断回合（暂不支持）",
        [" also changes stats (not yet)"] = " 还会改变属性（暂不支持）",
        ["'s damage (not yet)"] = "的伤害（暂不支持）",
        ["'s effect (not yet)"] = "的效果（暂不支持）",
        ["'s healing (not yet)"] = "的治疗（暂不支持）",
    };

    /// <summary>The English text in the active language (English when it has no translation).</summary>
    public static string T(string en) => IsChinese && Zh.TryGetValue(en, out string? text) ? text : en;

    /// <summary>A format string in the active language, filled in; English when the translation is missing or wrong.</summary>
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
        catch (Exception) { return theme; }
    }
}
