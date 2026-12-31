using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Merchant;

/// <summary>
/// Simplified Chinese (zh-CN) for the Merchant page, its top-bar button and its status messages. The key is the
/// English text exactly as the code writes it; English is the fallback for anything missing. The game's own names
/// (items, currencies, skills...) are already in Chinese when the game is in Chinese and stay as the game writes
/// them otherwise. Chinese is shown when the game's locale is Simplified or Traditional Chinese.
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

    /// <summary>True when the game's locale is Simplified or Traditional Chinese.</summary>
    public static bool IsChinese
    {
        get
        {
            string l = Locale.Replace('-', '_').ToLowerInvariant();
            return l.StartsWith("zh");
        }
    }

    /// <summary>The locale used for the next lookup, or null to read the game's own.</summary>
    public static void SetLocale(string? locale) => s_locale = locale;

    public static readonly Dictionary<string, string> Zh = new(StringComparer.Ordinal)
    {
        // ---- MerchantMod.cs: top-bar button, tooltip and log messages
        ["Merchant"] = "商人",
        ["Merchant  (F3)\nRaw materials for sale, and goods he buys for more than the bank pays.\nNew goods every {0} hours."] = "商人（F3）\n出售原材料，并以高于仓库的价格收购物品。\n每 {0} 小时来一批新货。",
        ["New goods have arrived."] = "新货到了。",
        ["He is looking for {0}."] = "他正在寻找：{0}。",
        ["{0} (you have {1})"] = "{0}（你有 {1} 个）",
        ["Ready. Open a character: the Merchant is in the top bar, between Bank and Shop (or press F3)."] = "已就绪。打开角色后，商人位于顶栏的仓库与商店之间（或按 F3）。",
        ["Open a character first (the merchant does not come to the main menu)."] = "请先打开一个角色（商人不会出现在主菜单）。",
        ["The merchant's page could not be opened: {0}"] = "无法打开商人的页面：{0}",
        ["The game's top bar was not found; the merchant opens with F3 only."] = "未找到游戏的顶栏；只能按 F3 打开商人。",
        ["The Merchant button is in the top bar, between Bank and Shop."] = "商人按钮已放在顶栏的仓库与商店之间。",
        ["The Merchant button could not be placed (F3 still works): {0}"] = "无法放置商人按钮（F3 仍然可用）：{0}",

        // ---- MerchantPage.cs: messages and page title
        ["Travelling Merchant"] = "旅行商人",
        ["The page's background could not be set: {0}"] = "无法设置页面的背景：{0}",
        ["The page's background could not be taken away: {0}"] = "无法移除页面的背景：{0}",

        // ---- MerchantWindow.cs: section headings and side panel
        ["For sale this visit"] = "本次出售",
        ["He is looking for"] = "他正在寻找",
        ["What he sells"] = "他卖什么",
        ["Raw materials you are already able to gather, for {0} times what the bank pays."] = "你已经能采集的原材料，价格为仓库售价的 {0} 倍。",
        ["What he buys"] = "他买什么",
        ["What he is looking for, at {0} times the bank price."] = "他正在寻找的物品，按仓库价格的 {0} 倍收购。",
        ["When"] = "何时",
        ["He comes back with new goods every {0} hours."] = "他每 {0} 小时带着新货回来。",
        ["Your order"] = "你的订购",
        ["Choose one raw material: from the next visit on he always has it with him."] = "选择一种原材料：从下一次到访起，他总是会带上它。",
        ["Nothing ordered"] = "未订购",

        // ---- MerchantWindow.cs: card captions and status
        ["You have"] = "你有",
        ["In stock"] = "库存",
        ["Still wants"] = "仍需",
        ["He is back with new goods."] = "他带着新货回来了。",
        ["He has nothing for you yet: gather something first (cut a tree, mine a rock), then he will know what to bring."] = "他暂时没有你可以买的东西：先采集一些（砍树、挖矿），然后他就会知道该带什么。",
        ["He is not looking for anything this visit."] = "他这次到访没有在寻找任何东西。",
        ["You have {0} gold"] = "你有 {0} 金币",
        ["New goods in {0}"] = "新货还有 {0}",
        ["less than a minute"] = "不到 1 分钟",
        ["{0}  (bank {1})"] = "{0}（仓库 {1}）",
        ["Choose a raw material and he always has it with him, from the next visit on."] = "选择一种原材料，从下一次到访起，他总是会带上它。",
        ["He brings {0} on every visit."] = "他每次到访都会带上 {0}。",
        ["He brings {0} on every visit, from the next one on (in {1})."] = "他每次到访都会带上 {0}，从下一次开始（还有 {1}）。",
        ["sold out"] = "已售罄",
        ["has enough"] = "已足够",
        ["Buy {0} for {1} gold"] = "购买 {0} 个，花费 {1} 金币",
        ["Sell {0} for {1} gold"] = "出售 {0} 个，获得 {1} 金币",
        ["Sold out until the next visit."] = "已售罄，下一次到访再见。",
        ["Not enough gold."] = "金币不足。",
        ["He does not have that many left."] = "他没有那么多存货了。",
        ["Not enough gold for that many."] = "金币不足以购买这么多。",
        ["He has enough of it until the next visit."] = "在下一次到访前他已经不需要更多了。",
        ["You have none."] = "你没有这个物品。",
        ["You do not have that many."] = "你没有这么多。",
        ["He does not want that many."] = "他不需要这么多。",
        ["ORDERED"] = "已订购",
        ["BARGAIN"] = "特价",
        ["RARE"] = "稀有",

        // ---- Market.cs: status and error messages
        ["The bank was not found."] = "未找到仓库。",
        ["{0}: sold out until the next visit."] = "{0}：已售罄，下一次到访再见。",
        ["Not enough gold: one {0} costs {1}."] = "金币不足：一个 {0} 要 {1} 金币。",
        ["Your bank is full."] = "你的仓库已满。",
        ["Bought {0} {1} for {2} gold."] = "已购买 {0} 个{1}，花费 {2} 金币。",
        [" Your bank had no room for more."] = " 仓库放不下更多了。",
        ["{0}: he has enough of it until the next visit."] = "{0}：他已经足够了，下一次到访再说。",
        ["{0} is locked in your bank. Unlock it there first."] = "{0} 在你的仓库中已锁定，请先在仓库解锁。",
        ["You have no {0}."] = "你没有 {0}。",
        ["{0} could not be taken out of your bank."] = "无法从仓库取出 {0}。",
        ["Sold {0} {1} for {2} gold (the bank would have paid {3})."] = "已出售 {0} 个{1}，获得 {2} 金币（仓库只会支付 {3}）。",
        ["He cannot bring {0}: it is not something you are able to gather yet."] = "他无法带来 {0}：你还不能采集它。",
        ["You have no order with him."] = "你没有向他订购任何东西。",
        ["{0} is already on order."] = "已经订购了 {0}。",
        ["Order cancelled. From the next visit on he brings what he likes."] = "订购已取消。从下一次到访起，他会随意带货物。",
        ["Ordered: he brings {0} on every visit from the next one on (in {1}), until you order something else."] = "已订购：从下一次到访起（还有 {1}），他每次都会带上 {0}，直到你订购其他物品。",

        // ---- logs
        ["The merchant arrived for '{0}': {1} thing(s) for sale, {2} wanted."] = "商人已到达“{0}”：出售 {1} 种商品，收购 {2} 种。",
        ["The game's gathering data could not be read: {0}"] = "无法读取游戏的采集数据：{0}",
        ["The game's recipes could not be read: {0}"] = "无法读取游戏的配方数据：{0}",
        ["merchant.json could not be read, starting fresh: {0}"] = "无法读取 merchant.json，已重新开始：{0}",
        ["merchant.json could not be written: {0}"] = "无法写入 merchant.json：{0}",
    };

    /// <summary>The English text in the active language (English when it has no translation).</summary>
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
