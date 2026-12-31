using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace BulkSell;

/// <summary>
/// Simplified Chinese (zh-CN) for the Bulk Sell window and the bank buttons. The key is the English text exactly
/// as the code writes it; English is the fallback for anything missing. The game's own names (items, currencies,
/// skills...) come from the game's localisation and stay as the game writes them: with the game in Chinese they
/// are Chinese already, with the game in another language they stay in it.
/// Turning it off is done through the game's language (only a zh locale shows Chinese).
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

    /// <summary>The game is in Simplified or Traditional Chinese.</summary>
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
        // ---- shared words
        ["Close"] = "关闭",

        // ---- BulkSellMod.cs (bank buttons, log and tips)
        ["Ready. Open the bank and press \"Bulk sell\", or press {0}."] = "已就绪。打开仓库后点击“批量出售”，或按 {0}。",
        ["Bulk Sell: open a character first (the window does not work on the main menu)."] = "批量出售：请先打开一个角色（主菜单下窗口不可用）。",
        ["The bank's search box was not found where expected (the game may have been updated). Use {0} instead."] = "未在预期位置找到仓库搜索框（游戏可能已更新）。请改用 {0}。",
        ["Pick many items and sell them in one go"] = "选择多件物品并一次性出售",
        ["Bulk sell"] = "批量出售",
        ["Sell junk"] = "出售垃圾",
        ["Sell junk ({0})"] = "出售垃圾（{0}）",
        ["Bury all"] = "全部埋葬",
        ["Bury all ({0})"] = "全部埋葬（{0}）",
        ["Open all"] = "全部打开",
        ["Open all ({0})"] = "全部打开（{0}）",
        ["Buries every bone and other buriable item in the bank. Locked items are left alone. Asks once before burying."] = "埋葬仓库中所有骨头以及其他可埋葬的物品。已锁定的物品不受影响。执行前会确认一次。",
        ["Opens every chest, bag and other openable item in the bank. Locked items are left alone. Asks once before opening."] = "打开仓库中所有箱子、袋子以及其他可打开的物品。已锁定的物品不受影响。执行前会确认一次。",
        ["Bury {0:N0} for {1}?"] = "埋葬 {0:N0} 件，获得 {1}？",
        ["Buried {0:N0}: +{1}"] = "已埋葬 {0:N0} 件：+{1}",
        ["Open {0:N0} item(s)?"] = "打开 {0:N0} 件？",
        ["Opened {0:N0}, then the bank was full"] = "已打开 {0:N0} 件，随后仓库已满",
        ["Opened {0:N0}: {1} kind(s) of items"] = "已打开 {0:N0} 件：获得 {1} 种物品",
        ["You have no junk list yet. Open \"Bulk sell\", mark the items you never want and press \"Add marked to junk\"."] = "你还没有垃圾列表。打开“批量出售”，勾选不想要的物品，然后点击“将已勾选加入垃圾列表”。",
        ["Nothing from your junk list ({0} item(s)) is in the bank."] = "垃圾列表（{0} 件）中的物品都不在仓库里。",
        ["Sells everything from your junk list that is in the bank. Asks once before selling."] = "出售垃圾列表中所有在仓库里的物品。执行前会确认一次。",
        ["Sell {0:N0} for {1}?"] = "出售 {0:N0} 件，获得 {1}？",
        ["Sold {0:N0}: +{1}"] = "已出售 {0:N0} 件：+{1}",

        // ---- Window.cs (the table page)
        ["Search the bank..."] = "搜索仓库...",
        ["Only gear of this level or lower (a rare item's item level, else the level the gear asks for)."] = "仅显示此等级或更低的装备（稀有物品按物品等级，其他按装备要求的等级）。",
        ["Rarity"] = "稀有度",
        ["Affix"] = "词缀",
        ["Sell marked"] = "出售已勾选",
        ["Add marked to junk"] = "将已勾选加入垃圾列表",
        ["Remove marked from junk"] = "将已勾选移出垃圾列表",
        ["BULK SELL"] = "批量出售",
        ["Click a row to mark it, Shift+click to mark a range. Locked items never appear here."] = "点击一行即可勾选，Shift+点击可选中一段范围。已锁定的物品不会出现在这里。",
        ["Gear slot"] = "装备栏位",
        ["Any level"] = "任意等级",
        ["Level {0} or lower"] = "等级 {0} 或更低",
        ["Any rarity"] = "任意稀有度",
        ["Normal"] = "普通",
        ["Magic"] = "魔法",
        ["Rare"] = "稀有",
        ["Unique"] = "独特",
        ["Magic + Rare"] = "魔法 + 稀有",
        ["Clear filters"] = "清除筛选",
        ["Mark:"] = "勾选：",
        ["All shown"] = "全部显示项",
        ["None"] = "全不选",
        ["Invert shown"] = "反选显示项",
        ["Keep of each:"] = "每件保留：",
        ["This many of every marked item stay in the bank."] = "每个已勾选物品在仓库中保留这么多个。",
        ["Sell"] = "出售",
        ["Item"] = "物品",
        ["Level"] = "等级",
        ["In bank"] = "仓库数量",
        ["Each"] = "单价",
        ["You get"] = "可获得",
        ["Puts the marked items on your junk list (remembered for this character).\nThe \"Sell junk\" button in the bank sells everything on it."] = "将已勾选的物品加入垃圾列表（按此角色记住）。\n仓库中的“出售垃圾”按钮会出售列表中的所有物品。",
        ["Takes the marked items off your junk list. Tip: \"My junk list\" marks everything on it."] = "将已勾选的物品移出垃圾列表。提示：“我的垃圾列表”会勾选列表中的所有物品。",
        ["Auto-sell"] = "自动出售",
        ["Back to the list"] = "返回列表",
        ["All tabs"] = "所有标签页",
        ["Tab {0}"] = "标签页 {0}",
        ["Any kind"] = "任意类别",
        ["Untagged"] = "未分类",
        ["Any item"] = "任意物品",
        ["All gear"] = "所有装备",
        ["Not gear"] = "非装备",
        ["Any affix"] = "任意词缀",
        ["{0} locked stack(s) are protected and not listed."] = "已保护 {0} 个锁定堆叠，未列出。",
        ["SELL"] = "出售",
        ["junk"] = "垃圾",
        ["Nothing marked.  {0} of {1} stacks shown."] = "尚未勾选。已显示 {0} / {1} 个堆叠。",
        ["{0} stack(s), {1:N0} item(s) marked  ->  {2}"] = "已勾选 {0} 个堆叠，共 {1:N0} 件  ->  {2}",
        ["My junk list ({0})"] = "我的垃圾列表（{0}）",
        ["{0} item(s) added to your junk list ({1} on it). \"Sell junk\" in the bank sells them with two clicks."] = "已将 {0} 件加入垃圾列表（列表中共 {1} 件）。仓库中的“出售垃圾”点两次即可出售它们。",
        [" {0} rare item(s) left off: each is one of a kind, sell those with Rarity and \"Sell marked\"."] = " 有 {0} 件稀有物品未加入：它们都是独一无二的，请用稀有度筛选和“出售已勾选”来出售。",
        ["{0} item(s) taken off. Your junk list is empty now."] = "已移出 {0} 件。你的垃圾列表现在是空的。",
        ["{0} item(s) taken off your junk list ({1} left on it)."] = "已从垃圾列表移出 {0} 件（列表中还剩 {1} 件）。",
        ["Click again: sell {0:N0} item(s)"] = "再次点击：出售 {0:N0} 件",
        ["About to sell {0:N0} item(s) from {1} stack(s) for {2}. Click the button again to confirm."] = "即将从 {1} 个堆叠出售 {0:N0} 件，获得 {2}。再点一次按钮确认。",
        ["Sold {0:N0} item(s) for {1}."] = "已出售 {0:N0} 件，获得 {1}。",

        // ---- the gear tooltip on a rare item row
        ["{0} {1}, item level {2}"] = "{0} {1}，物品等级 {2}",
        ["{0} {1} {2} gear"] = "{0} {1}（{2}装备）",
        ["Auto-sell rule: {0}"] = "自动出售规则：{0}",
        ["{0} gear"] = "{0}装备",
        ["{0} {1}"] = "{0} {1}",

        // ---- WindowAuto.cs (the auto-sell page)
        ["Rules that sell new Magic and Rare items as they drop (One Style)."] = "新掉落的魔法和稀有物品按规则自动出售（需要 One Style）。",
        ["Auto-sell new rare items"] = "自动出售新获得的稀有物品",
        ["Reset rules"] = "重置规则",
        ["Click again: reset"] = "再次点击：重置",
        ["Every Magic item"] = "所有魔法物品",
        ["Every Rare item"] = "所有稀有物品",
        ["3-affix Rares"] = "3 词缀稀有物品",
        ["Melee"] = "近战",
        ["Ranged"] = "远程",
        ["As they drop: never what is already in the bank."] = "仅限新掉落：不会处理仓库中已有的物品。",
        ["Ready-made rules..."] = "预设规则...",
        ["Sets the rarity, style and level rules in one go. Your Sell and Keep affixes stay as they are."] = "一次性设置稀有度、风格和等级规则。你设置的出售与保留词缀保持不变。",
        ["Turns every rule off and forgets every affix choice (asks once)."] = "关闭所有规则并忘记所有词缀选择（会确认一次）。",
        ["   Magic below"] = "   魔法低于",
        ["Rare below"] = "稀有低于",
        ["off"] = "关闭",
        ["item level {0}"] = "物品等级 {0}",
        ["Gear for"] = "其他风格的装备",
        ["Sells Magic and Rare gear for the combat styles that are not your One Style class: your character\ncannot use it. This rule goes before Keep affixes. Rings, amulets and capes fit every class and never count.\nIf you ever change your class, the gear of your new style may already have been sold."] = "出售不属于你 One Style 职业的战斗风格装备：你的角色\n无法使用它们。此规则优先于保留词缀。戒指、护符和披风适用于所有职业，不计入。\n如果你之后更换了职业，新职业的装备可能已被出售。",
        ["   also"] = "   另外",
        ["Sells Magic and Rare gear for {0}, whatever your class (goes before Keep affixes)."] = "无论你的职业是什么，都出售 {0} 的魔法和稀有装备（优先于保留词缀）。",
        ["Sells Magic and Rare items of some gear slots (e.g. the slot you wear a Unique in)."] = "出售指定装备栏位的魔法和稀有物品（例如你佩戴独特装备的栏位）。",
        ["Sell these slots:"] = "出售这些栏位：",
        ["Hide slots"] = "隐藏栏位",
        ["Sell by slot"] = "按栏位出售",
        ["Affixes: click to cycle  off → Sell (red) → Keep (green). Keep saves an item from every rule but the style rule. The number is how many unlocked items in the bank have it."] = "词缀：点击循环切换 关闭 → 出售（红）→ 保留（绿）。保留可使物品免受除风格规则以外的所有规则影响。数字表示仓库中有多少件未锁定物品带有该词缀。",
        ["Search affixes..."] = "搜索词缀...",
        ["All"] = "全部",
        ["Active"] = "已设置",
        ["Active ({0})"] = "已设置（{0}）",
        ["Attack"] = "攻击",
        ["On hit"] = "命中时",
        ["Defence"] = "防御",
        ["Gains"] = "收益",
        ["Only the affixes you set to Sell or Keep."] = "仅显示你设置为出售或保留的词缀。",
        ["Keep"] = "保留",
        ["Only ones in the bank"] = "仅显示仓库中有的",
        ["Sell matching items now"] = "立即出售匹配物品",
        ["Click again: sell {0}"] = "再次点击：出售 {0}",
        ["Show in the list ({0})"] = "在列表中显示（{0}）",
        ["Show in the list"] = "在列表中显示",
        ["Sells what the rules match among the rare items in the bank now (locked ones never). Asks once."] = "立即出售仓库中符合规则的稀有物品（已锁定的不会出售）。会确认一次。",
        ["Opens the list with only these items, all marked: unmark what you want to keep, then \"Sell marked\"."] = "打开仅包含这些物品的列表并全部勾选：取消勾选你想保留的物品，然后点击“出售已勾选”。",
        ["Auto-sell matches only  x"] = "仅显示自动出售匹配项  ×",
        ["The list shows only the items the auto-sell rules match. Click to show the whole bank again."] = "列表仅显示符合自动出售规则的物品。点击可重新显示整个仓库。",
        ["{0} ({1})"] = "{0}（{1}）",
        ["Other styles (needs a One Style class)"] = "其他风格（需要 One Style 职业）",
        ["Other styles ({0})"] = "其他风格（{0}）",

        // ---- auto page: tips, notes, preview, history
        ["Sold {0:N0} rare item(s) for {1}."] = "已出售 {0:N0} 件稀有物品，获得 {1}。",
        ["The {0} item(s) the auto-sell rules match, all marked. Unmark what you want to keep, then press \"Sell marked\"."] = "自动出售规则匹配的 {0} 件物品已全部勾选。取消勾选你想保留的物品，然后点击“出售已勾选”。",
        ["Your class: {0}. "] = "你的职业：{0}。",
        ["Locked, worn and Unique items are never sold."] = "已锁定、已穿戴和独特物品永远不会被出售。",
        ["The style rule needs a One Style class, so it stayed off."] = "风格规则需要 One Style 职业，因此保持关闭。",
        [" \"Low Rares\" starts once your class level is 30."] = " “低等级稀有物品”会在职业等级达到 30 级后生效。",
        ["Rules set: {0}. Your affix choices stayed as they were."] = "规则已设置：{0}。你的词缀选择保持不变。",
        ["Other styles + every Magic"] = "其他风格 + 所有魔法物品",
        ["Other styles + every Magic + low Rares"] = "其他风格 + 所有魔法物品 + 低等级稀有物品",
        ["Late game: only 4-affix Rares of my style"] = "后期：仅我的风格 4 词缀稀有物品",
        ["Every auto-sell rule is off and the affix choices are gone."] = "所有自动出售规则已关闭，词缀选择也已清除。",
        ["Now: {0}. Click: sell every Magic and Rare {1} (a Keep affix still saves one)."] = "当前：{0}。点击：出售所有魔法和稀有{1}（保留词缀仍可保住物品）。",
        ["{0}: {1}\nIn the bank now: {2} item(s).\nNow: {3}. Click: off → Sell → Keep → off."] = "{0}：{1}\n仓库现有：{2} 件。\n当前：{3}。点击：关闭 → 出售 → 保留 → 关闭。",
        ["3-affix Rare"] = "3 词缀稀有",
        ["other style gear"] = "其他风格装备",
        ["every Magic"] = "所有魔法物品",
        ["every Rare"] = "所有稀有物品",
        ["item level {0} < {1}"] = "物品等级 {0} < {1}",
        ["{0} slot"] = "栏位：{0}",
        ["affix {0}"] = "词缀：{0}",
        [" \"Every Rare item\" is on: every new Rare will be sold."] = " 已开启“所有稀有物品”：所有新获得的稀有物品都会被出售。",
        ["  Many Rare items match: look at them in the list before {0}."] = "  有多件稀有物品匹配：请先在列表中查看，再{0}。",
        ["you sell them"] = "出售它们",
        ["you turn auto-sell on"] = "开启自动出售",
        ["Nothing in the bank matches the rules now."] = "仓库中当前没有物品符合规则。",
        ["In the bank now: {0} item(s) match ({1} Rare), about {2:N0} gold: "] = "仓库现有：{0} 件符合（{1} 件稀有），约 {2:N0} 金币：",
        ["Auto-sell is on. Nothing sold yet."] = "自动出售已开启。尚未出售任何物品。",
        ["Auto-sell is off."] = "自动出售已关闭。",
        ["Auto-sold this session: {0:N0} for {1}. Last: {2}"] = "本会话自动出售：{0:N0} 件，获得 {1}。最近：{2}",
        ["Hide the last sales"] = "隐藏最近出售记录",
        ["Last {0} sales"] = "最近 {0} 次出售",

        // ---- Game names (only when One Style's facts or an affix line are in English)
        ["Weapon"] = "武器", ["Offhand"] = "副手", ["Ammo"] = "弹药", ["Helmet"] = "头盔", ["Torso"] = "胸甲",
        ["Legs"] = "护腿", ["Gloves"] = "手套", ["Boots"] = "靴子", ["Cape"] = "披风", ["Amulet"] = "护符", ["Ring"] = "戒指",

        // ---- Log messages (visible in the mod log, kept translatable)
        ["Auto-sell stopped for this frame: {0}"] = "自动出售在本帧停止：{0}",
        ["The junk list could not be read: {0}"] = "无法读取垃圾列表：{0}",
        ["The junk list could not be saved: {0}"] = "无法保存垃圾列表：{0}",
        ["The auto-sell rules could not be read ({0}): auto-sell is off until they can."] = "无法读取自动出售规则（{0}）：在能读取之前自动出售保持关闭。",
        ["The auto-sell rules could not be saved: {0}"] = "无法保存自动出售规则：{0}",
        ["Auto-sell: sold {0} rare item(s) for {1}: {2}."] = "自动出售：已出售 {0} 件稀有物品，获得 {1}：{2}。",
        ["nothing"] = "无",
        ["could not be understood ({0}); "] = "无法解析（{0}）；",
        ["it was kept as {0}"] = "已另存为 {0}",
        ["it could not be set aside"] = "无法另存",
        [" and a new one is started."] = "，并已新建一个文件。",
    };

    /// <summary>The English text in the active language (English when it has no translation).</summary>
    public static string T(string en) => IsChinese && Zh.TryGetValue(en, out string? text) ? text : en;

    /// <summary>A format string in the active language, filled in; English when the translation is missing.</summary>
    public static string F(string en, params object[] args)
    {
        string text = T(en);
        try { return string.Format(CultureInfo.CurrentCulture, text, args); }
        catch (FormatException) { return string.Format(CultureInfo.CurrentCulture, en, args); }
    }

    /// <summary>A game term (slot, style, rarity) in the active language.</summary>
    public static string Term(string en) => T(en);

    /// <summary>The window theme with Chinese fallback fonts so CJK glyphs are never missing.</summary>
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
