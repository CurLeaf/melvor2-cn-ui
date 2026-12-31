using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Multitask;

/// <summary>
/// 本模组窗口的中文文本。英语原文是键；游戏处于简体/繁体中文区域时显示中文，否则显示英文。
/// 物品、技能、怪物等游戏名称来自游戏自身的本地化，这里只翻译模组自己的界面文字。
/// </summary>
public static class Lang
{
    static readonly Dictionary<string, string> Zh = new(StringComparer.Ordinal)
    {
        // ---- MultitaskMod.cs（日志与提示）
        ["Ready. Press {0} while a character is open."] = "已就绪。打开角色后按 {0}。",
        ["Multitask: open a character first (the window does not work on the main menu)."] = "Multitask：请先打开一个角色（主菜单下窗口不可用）。",

        // ---- SlotWindow.cs
        ["MULTITASK"] = "多任务",
        ["Start something new and what you were doing keeps running."] = "开始新动作时，你原本在做的动作会继续运行。",
        ["Close"] = "关闭",
        ["Extra slots"] = "额外槽位",
        ["One slot less: the oldest of your kept actions is stopped."] = "减少一个槽位：保留列表中最旧的动作会被停止。",
        ["One slot more: one more of your recent actions keeps running."] = "增加一个槽位：再多一个最近的动作可以继续运行。",
        ["Off"] = "关闭",
        ["No extra slot: one action at a time, the plain game."] = "不使用额外槽位：一次只做一件事，与原版游戏相同。",
        ["2"] = "2",
        ["Two extra slots: your last three actions run together."] = "两个额外槽位：最近三个动作一起运行。",
        ["All ({0})"] = "全部（{0}）",
        ["Every slot: every action you start keeps running, all of them at once."] = "全部槽位：你开始的每个动作都会继续运行，同时进行。",
        ["Running together right now (your latest first):"] = "当前一起运行的动作（最新的排在最前）：",
        ["x"] = "x",
        ["Take this action off the list. It stops and is not started again."] = "将此动作从列表移除。它会停止，并且不会被重新启动。",
        ["Lock"] = "锁定",
        ["Locked"] = "已锁定",
        ["Locked: starting something new never pushes this action out of its slot. One slot always stays free for switching.\nIts own Stop button and the x still stop it. The Action Queue runs its steps only in the slots that are not locked."] = "已锁定：开始新动作时不会把这个动作挤出它的槽位。始终会保留一个空闲槽位用于切换。\n它自己的停止按钮和 x 仍可停止它。动作队列只会在未锁定的槽位中运行它的步骤。",
        ["Keep an action on the list when its materials run out (it goes on when there are some again)"] = "材料耗尽时保留在列表中（材料恢复后继续）",
        ["Off: an action that runs out of materials (cooking with no fish left...) leaves the list, as if you pressed Stop."] = "关闭：材料耗尽的动作（例如没有鱼时的烹饪……）会离开列表，就像你按了停止。",
        ["Nothing to pick here. Play as usual: when you start a new action, the one before it keeps going next to it.\nEach extra slot keeps one more of your recent actions running: 1 slot = your last two, 2 = your last three, {0} = all of them. When there is no room, an action whose materials ran out makes room first.\nTo drop an action, press the x next to it here, or its own Stop button in the game. A skill can only do one thing: choose another rock or recipe and it just switches.\nLock an action to keep it in its slot: new actions then swap only among the slots that are not locked, so you can switch quickly without stopping it by mistake (one slot always stays free).\nAn action waits when its materials run out and goes on when there are some again (unless you untick the box above). A fight is dropped if your character dies."] = "这里不需要选择。照常游戏即可：开始新动作时，之前的动作会继续在旁边运行。\n每个额外槽位多保留一个最近的动作：1 个槽位 = 最近两个，2 个 = 最近三个，{0} 个 = 全部动作。没有空位时，材料耗尽的动作会先让出位置。\n要移除动作，点击这里它旁边的 x，或游戏里它自己的停止按钮。每个技能一次只能做一件事：选择另一块岩石或配方时只会切换。\n锁定动作可把它留在槽位中：之后的新动作只会在未锁定的槽位间切换，这样你可以快速切换而不误停它（始终会保留一个空闲槽位）。\n材料耗尽时动作会等待，材料恢复后继续（除非你取消勾选上面的复选框）。角色死亡时战斗动作会被移除。",
        ["\nWant steps in a set order (cut, then burn; fish, then cook)? Open Action Queue (F6, or the Mods button) and give steps Lane 1, Lane 2...: every lane runs its own steps in order, side by side."] = "\n想要按固定顺序执行步骤（先砍树再生火；先钓鱼再烹饪）？打开动作队列（F6 或模组按钮），给步骤分配分道 1、分道 2……：每个分道会按顺序并行运行自己的步骤。",
        ["One action at a time (the plain game)."] = "一次一个动作（原版游戏）。",
        ["Up to {0} actions at the same time."] = "最多同时进行 {0} 个动作。",
        ["1.  (nothing yet: start an action in the game)"] = "1.  （暂无动作：请在游戏中开始一个动作）",
        ["{0}.  (free)"] = "{0}.  （空闲）",
        ["{0}.  (free: the action before your next one will go here)"] = "{0}.  （空闲：你下一次开始动作时的前一个动作会放在这里）",
        ["starting..."] = "启动中...",
        ["[locked]  "] = "[已锁定]  ",
        ["No extra slot: one action at a time."] = "无额外槽位：一次一个动作。",
        ["Start another action in the game: the one you are doing now will keep running."] = "在游戏中开始另一个动作：你当前正在做的动作会继续运行。",
        ["{0} actions are running together."] = "{0} 个动作正在一起运行。",
        [" {0} locked."] = " 已锁定 {0} 个。",
        ["running"] = "运行中",
        ["waiting: this skill is doing something else"] = "等待中：该技能正在做其他事情",
        ["waiting: the materials have run out"] = "等待中：材料已耗尽",
        ["waiting: collecting materials ({0}/{1})"] = "等待中：正在收集材料（{0}/{1}）",
        ["waiting: {0}"] = "等待中：{0}",

        // ---- Slots.cs（日志与状态栏）
        ["Your character died, so {0} was dropped."] = "你的角色已死亡，因此 {0} 已被移除。",
        ["{0} is no longer locked: there are fewer slots now."] = "{0} 不再锁定：当前槽位变少了。",
        ["{0} was dropped: its materials ran out."] = "{0} 已被移除：材料耗尽。",
        ["{0} is an Action Queue step: the queue decides when it runs."] = "{0} 是动作队列的步骤：由队列决定何时运行它。",
        ["Switch on an extra slot first: a lock keeps an action running next to your next one."] = "请先开启一个额外槽位：锁定能让动作与你接下来的动作同时运行。",
        ["At most {0} locked (one slot stays free for switching): unlock one first, or add a slot."] = "最多锁定 {0} 个（始终保留一个空闲槽位用于切换）：请先解锁一个，或增加一个槽位。",
        ["{0} is locked: new actions will not push it out."] = "{0} 已锁定：新动作不会把它挤出槽位。",
        ["{0} is unlocked."] = "{0} 已解锁。",
        ["{0} was taken off the list."] = "{0} 已从列表移除。",
        ["{0} was dropped: {1}."] = "{0} 已被移除：{1}。",
        ["Multitask: the game's 'stop when' handler was not found; it is not kept across restarts."] = "Multitask：未找到游戏的“停止时机”处理器；重启后不会保留它。",
        ["Multitask: the 'stop when' of a skill could not be watched: {0}"] = "Multitask：无法监视技能的“停止时机”：{0}",
        ["Multitask: a 'stop when' could not be noted: {0}"] = "Multitask：无法记录“停止时机”：{0}",
        ["Multitask: the 'stop when' of {0} could not be put back: {1}"] = "Multitask：无法恢复 {0} 的“停止时机”：{1}",
        ["Multitask: {0} goes on from where it was ({1})."] = "Multitask：{0} 从上次中断处继续（{1}）。",
        ["The slots could not be saved: {0}"] = "无法保存槽位：{0}",
        ["Multitask failed: {0}"] = "Multitask 运行出错：{0}",
        ["The bottom bar could not follow the page: {0}"] = "底栏无法跟随页面：{0}",
        ["The bottom bar could not be refreshed: {0}"] = "无法刷新底栏：{0}",
        ["Multitask: the progress of {0} could not be noted: {1}"] = "Multitask：无法记录 {0} 的进度：{1}",
        ["Multitask: the progress of {0} could not be put back: {1}"] = "Multitask：无法恢复 {0} 的进度：{1}",
        ["Multitask: the Agility entry fee could not be set aside: {0}"] = "Multitask：无法暂存灵巧入场费：{0}",

        // ---- Progress.cs（进度恢复说明）
        ["heist stage {0}"] = "盗窃阶段 {0}",
        ["survey"] = "调查",
        ["obstacle {0} of {1}"] = "障碍 {0}/{1}",
        ["dungeon monster {0} of {1}"] = "地下城怪物 {0}/{1}",
        ["tracking {0}/{1}"] = "追踪 {0}/{1}",
        ["trapping {0}/{1}"] = "设陷阱 {0}/{1}",
        ["idle"] = "空闲",
        ["preparing"] = "准备中",
        ["heating"] = "加热中",
        ["stirring"] = "搅拌中",
        ["bottling"] = "装瓶中",

        // ---- ActionQueue/Targets.cs 的共享启动失败提示（经 Targets.Say 接入）
        ["slayer master has no task to give right now"] = "该屠杀者导师目前没有可派发的任务",
        ["it could not be started (materials missing?)"] = "无法启动（缺少材料？）",
        ["its requirements are not met yet"] = "其要求尚未满足",
        ["it no longer exists in the game"] = "游戏中已不存在",
        ["no trap for it in the bank (it needs {0})"] = "仓库中没有可用的陷阱（需要 {0}）",
        ["this slayer master is not unlocked yet"] = "该屠杀者导师尚未解锁",
        ["the task monster's area ({0}) is not unlocked yet"] = "任务怪物的区域（{0}）尚未解锁",
        ["the task monster ({0}) cannot be fought yet"] = "任务怪物（{0}）暂时无法战斗",
        ["choose a path for it on the Agility page first"] = "请先在灵巧页面为它选择一个路线",
        ["the game does not show it yet"] = "游戏尚未显示它",
        [" or "] = " 或 ",
        ["needs {0}"] = "需要 {0}",
        ["a trap"] = "一个陷阱",
    };

    static string? s_locale;

    /// <summary>游戏当前区域（设置时优先，便于测试与游戏本地化一致）。</summary>
    static string Locale
    {
        get
        {
            if (s_locale != null) return s_locale;
            try { return TranslationServer.GetLocale() ?? ""; }
            catch { return ""; }
        }
    }

    /// <summary>当前是否显示中文：游戏区域为简体/繁体中文，或已设置为本模组的中文区域。</summary>
    public static bool IsChinese
    {
        get
        {
            string l = Locale.Replace('-', '_').ToLowerInvariant();
            return l.StartsWith("zh");
        }
    }

    /// <summary>给窗口主题加上中文回退字体，避免当前字体缺少 CJK 字形。</summary>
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

    /// <summary>设置当前区域（null 恢复读取 TranslationServer）。</summary>
    public static void SetLocale(string? locale) => s_locale = locale;

    /// <summary>把英文原文换成当前语言的文本；带数字的整句也可先按英文模板构造再查表。</summary>
    public static string T(string en) => IsChinese && Zh.TryGetValue(en, out string? text) ? text : en;

    /// <summary>中文用 <c>{0}</c>、<c>{1}</c> 占位，英文源模板用 <c>{name}</c>；查表前先把命名占位符换成位置号。</summary>
    public static string T(string en, params (string Name, object? Value)[] args) => T(FormatTemplate(en, args));

    /// <summary>带参数的整句格式文本（先查译文再填充）。</summary>
    public static string F(string en, params object[] args) => string.Format(CultureInfo.CurrentCulture, T(en), args);

    static string FormatTemplate(string en, (string Name, object? Value)[] args)
    {
        if (args.Length == 0) return en;
        string s = en;
        for (int i = 0; i < args.Length; i++)
        {
            string name = args[i].Name;
            var re = new System.Text.RegularExpressions.Regex(@"\{" + System.Text.RegularExpressions.Regex.Escape(name) + @"(:[^{}]*)?\}");
            s = re.Replace(s, m => "{" + i + (m.Groups[1].Success ? m.Groups[1].Value : "") + "}");
        }
        return s;
    }

    /// <summary>供 ActionQueue/Targets.cs 使用的 W(id, en, places) 适配器：按英文原文查找译文并填充命名占位符。</summary>
    public static string W(string id, string en, params (string Name, object? Value)[] args)
    {
        string text = T(en);
        if (args.Length == 0) return text;
        return System.Text.RegularExpressions.Regex.Replace(text, @"\{([A-Za-z_][A-Za-z0-9_]*)(:[^{}]*)?\}", m =>
        {
            foreach ((string Name, object? Value) a in args)
                if (a.Name == m.Groups[1].Value)
                    return a.Value is IFormattable f && m.Groups[2].Success ? f.ToString(m.Groups[2].Value[1..], CultureInfo.CurrentCulture) : a.Value?.ToString() ?? "";
            return m.Value;
        });
    }
}
