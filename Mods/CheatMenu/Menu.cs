using System;
using System.Collections.Generic;
using System.Linq;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Data.Items;
using Godot;
using static CheatMenu.Lang;

namespace CheatMenu;

/// <summary>
/// F8 改命菜单：总览只有刷取强度、掉落爽度、一键预设和几个入口；其余功能收进左侧分页。
/// 所有数值即时生效并按角色保存，高倍率与概率上限由 Features / Engine 在代码里强制。
/// </summary>
public sealed class Menu
{
    const float ToolNameWidth = 190, ValueWidth = 110, ResetWidth = 64;

    sealed class Section
    {
        public required string Title;
        public required Control Page;
        public required Button Button;
        public required Label Badge;
        public Func<int>? Count;
    }

    static readonly Theme s_theme = Style.Build();
    static readonly StyleBoxFlat s_rowOn = Style.Row(true), s_rowOff = Style.Row(false);
    readonly Theme _theme;
    readonly SceneTree _tree;
    readonly CanvasLayer _layer = new() { Layer = 120, Name = "CheatMenu", Visible = false };
    readonly Label _character = Style.Label("", Style.Muted);
    readonly Label _status = Style.Label("", Style.Good);
    readonly List<Section> _sections = new();
    readonly List<Action> _refreshers = new();
    readonly List<Action> _painters = new();
    readonly MarginContainer _pages = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
    readonly VBoxContainer _nav = new();
    readonly ButtonGroup _navGroup = new();
    bool _syncing;

    Game? _game;
    List<Item> _items = new(), _autoSellItems = new();
    List<Item> _droppable = new(), _lootShown = new();
    readonly List<(Item Item, int Uses)> _matShown = new();

    PickList<Item> _giveItem = null!, _autoSellAdd = null!;
    OptionButton _autoSellPick = null!, _skipPick = null!;
    LineEdit _lootSearch = null!, _matSearch = null!;
    OptionButton _lootShow = null!, _matShow = null!;
    Tree _lootTree = null!, _matTree = null!;
    Label _matStats = null!, _lootStats = null!;
    Label _powerSummary = null!, _dropSummary = null!, _presetNow = null!;
    Label _combatSummary = null!, _rogueSummary = null!;
    string _lootNote = "";
    Button _close = null!;

    public bool Visible => _layer.Visible;
    public Control Panel { get; private set; } = null!;
    public int PageCount => _sections.Count;
    public string PageTitle(int index) => _sections[index].Title;
    public Control PageControl(int index) => _sections[index].Page;
    public int CurrentPage => Math.Max(0, _sections.FindIndex(s => s.Page.Visible));
    public string CloseLabel => _close.Text;

    static readonly string[] PageTitles = { "总览", "战斗", "偷窃 / 灵巧", "掉落过滤", "材料", "更多" };

    public Menu(SceneTree tree)
    {
        _tree = tree;
        _theme = ThemeFor(s_theme);

        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.25f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(shade);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(1120, 700), Theme = _theme };
        panel.AddThemeStyleboxOverride("panel", Style.PanelFrame());
        center.AddChild(panel);
        Panel = panel;

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 0);
        panel.AddChild(root);

        // ---- 顶栏
        StyleBoxFlat headBox = Style.Box(Style.Sidebar, 0, null, 0, 18, 12);
        headBox.CornerRadiusTopLeft = headBox.CornerRadiusTopRight = 7;
        headBox.BorderColor = Style.Line;
        headBox.BorderWidthBottom = 1;
        var head = new PanelContainer();
        head.AddThemeStyleboxOverride("panel", headBox);
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 12);
        header.AddChild(Style.Label("改命菜单", Style.Accent, 20));
        _character.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _character.VerticalAlignment = VerticalAlignment.Center;
        _character.SizeFlagsVertical = Control.SizeFlags.Fill;
        header.AddChild(_character);
        header.AddChild(ResetAllButton());
        _close = MakeButton("", Hide);
        _close.Text = CloseText;
        header.AddChild(_close);
        head.AddChild(header);
        root.AddChild(head);

        // ---- 左侧分页 + 页面
        var body = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 0);
        root.AddChild(body);

        StyleBoxFlat sideBox = Style.Box(Style.Sidebar, 0, null, 0, 8, 10);
        sideBox.BorderColor = Style.Line;
        sideBox.BorderWidthRight = 1;
        var side = new PanelContainer { CustomMinimumSize = new Vector2(190, 0) };
        side.AddThemeStyleboxOverride("panel", sideBox);
        var sideColumn = new VBoxContainer();
        _nav.AddThemeConstantOverride("separation", 3);
        sideColumn.AddChild(_nav);
        sideColumn.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        Label version = Style.Label("改命菜单 " + (typeof(Menu).Assembly.GetName().Version?.ToString(3) ?? ""), Style.Muted, 12);
        version.HorizontalAlignment = HorizontalAlignment.Center;
        sideColumn.AddChild(version);
        side.AddChild(sideColumn);
        body.AddChild(side);

        foreach (string m in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
            _pages.AddThemeConstantOverride(m, 16);
        body.AddChild(_pages);

        BuildOverview(AddPage(0, () => 0));
        BuildCombat(AddPage(1, () => ActiveIn(Features.CombatSafety)));
        BuildRogue(AddPage(2, () => ActiveIn(Features.RogueSafety)));
        BuildLoot(AddPage(3, () => LootFilter.Count, scroll: false));
        BuildMaterials(AddPage(4, () => Unneeded.Count, scroll: false));
        BuildMore(AddPage(5, () => AutoSell.Ids.Count + (Engine.GetValue("bank.slots") > 0 ? 1 : 0) + (Engine.GetValue("speed.offlineHours") > 0 ? 1 : 0)));

        // ---- 底栏
        StyleBoxFlat footBox = Style.Box(Style.Sidebar, 0, null, 0, 18, 8);
        footBox.CornerRadiusBottomLeft = footBox.CornerRadiusBottomRight = 7;
        footBox.BorderColor = Style.Line;
        footBox.BorderWidthTop = 1;
        var foot = new PanelContainer();
        foot.AddThemeStyleboxOverride("panel", footBox);
        var footer = new HBoxContainer();
        _status.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _status.ClipText = true;
        footer.AddChild(_status);
        footer.AddChild(Style.Label("即时生效 · 按角色记住 · 上限写在代码里", Style.Muted, 12));
        foot.AddChild(footer);
        root.AddChild(foot);

        Engine.Changed += Repaint;
        tree.Root.AddChild(_layer);
        ShowPage(0);
        Refresh();
    }

    // ================================================================ 页面：总览

    void BuildOverview(VBoxContainer page)
    {
        Label intro = Style.Label("改命，不毁游戏。选一个强度，剩下的交给游戏。", Style.Muted, 12);
        page.AddChild(intro);

        // ---- 刷取强度
        VBoxContainer power = CardColumn();
        var powerHead = new HBoxContainer();
        powerHead.AddChild(Style.Label("刷取强度", Style.Text, 15));
        Label powerHint = Style.Label("经验、动作速度、游戏速度、伤害、掉落等全部联动，不再按技能分别调。", Style.Muted, 12);
        powerHint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        powerHint.ClipText = true;
        powerHint.TooltipText = powerHint.Text;
        powerHead.AddChild(powerHint);
        power.AddChild(powerHead);

        var powerRow = new HBoxContainer();
        powerRow.AddThemeConstantOverride("separation", 8);
        (string Label, string Tooltip)[] powerLabels =
        {
            ("1 温和", "接近原味，只稍微加快一点。"),
            ("2 轻松", "明显轻快，仍然有节奏。"),
            ("3 畅快", "进度飞快，适合日常刷取。"),
            ("4 尽兴", "大幅加速，适合快速追进度。"),
            ("5 爽刷", "档位上限：×5 经验与掉落，动作速度 ×5。"),
        };
        var powerGroup = new ButtonGroup();
        void PaintPower()
        {
            double v = Engine.GetValue(Features.Power);
            for (int i = 0; i < powerRow.GetChildCount(); i++)
                if (powerRow.GetChild(i) is Button b) b.SetPressedNoSignal(Math.Abs(v - (i + 1)) < 0.5);
            double s = Math.Clamp(v, 1, Features.MaxPower);
            _powerSummary.Text = $"经验与掉落 ×{s:0} · 动作速度 ×{s:0} · 游戏速度 ×{1 + (s - 1) * 0.25:0.##} · 战斗伤害/命中 ×{s:0} · 瞬间砍伐 {(s - 1) * 10:0}%";
        }
        for (int i = 0; i < powerLabels.Length; i++)
        {
            double value = i + 1;
            var b = new Button { Text = powerLabels[i].Label, ToggleMode = true, ButtonGroup = powerGroup, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36), TooltipText = powerLabels[i].Tooltip };
            b.Toggled += pressed =>
            {
                if (!pressed || _syncing) return;
                Engine.SetValue(Features.Power, value);
                Say($"刷取强度：{value:0} 档（经验 ×{value:0}，游戏速度 ×{1 + (value - 1) * 0.25:0.##}）");
            };
            powerRow.AddChild(b);
        }
        power.AddChild(powerRow);
        _powerSummary = Style.Label("", Style.Muted, 12);
        power.AddChild(_powerSummary);
        _painters.Add(PaintPower);
        page.AddChild(WrapCard(power));

        // ---- 掉落爽度
        VBoxContainer drop = CardColumn();
        var dropHead = new HBoxContainer();
        dropHead.AddChild(Style.Label("掉落爽度", Style.Text, 15));
        Label dropHint = Style.Label("同时决定：双倍产物、材料消耗减少、双倍掉落、补给保留。", Style.Muted, 12);
        dropHint.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        dropHint.ClipText = true;
        dropHint.TooltipText = dropHint.Text;
        dropHead.AddChild(dropHint);
        drop.AddChild(dropHead);

        var dropRow = new HBoxContainer();
        dropRow.AddThemeConstantOverride("separation", 8);
        (double Value, string Label, string Tooltip)[] dropLabels =
        {
            (0, "原味", "没有额外概率加成。"),
            (10, "小爽", "四项概率 +10%。"),
            (20, "正爽", "四项概率 +20%。"),
            (30, "很爽", "四项概率 +30%。"),
            (40, "爆爽", "四项概率 +40%。"),
            (50, "爽到爆", "档位上限：四项概率 +50%，不会变成 100%。"),
        };
        var dropGroup = new ButtonGroup();
        void PaintDrop()
        {
            double d = Engine.GetValue(Features.Drop);
            for (int i = 0; i < dropRow.GetChildCount(); i++)
                if (dropRow.GetChild(i) is Button b) b.SetPressedNoSignal(Math.Abs(d - dropLabels[i].Value) < 0.5);
            double v = Math.Clamp(d, 0, Features.MaxDrop);
            _dropSummary.Text = $"双倍产物 {v:0}% · 材料消耗减少 {v:0}% · 双倍掉落 {v:0}% · 补给保留 {v:0}%（代码上限 {Features.MaxDrop:0}%）";
        }
        foreach (var (value, label, tip) in dropLabels)
        {
            var b = new Button { Text = label, ToggleMode = true, ButtonGroup = dropGroup, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36), TooltipText = tip };
            b.Toggled += pressed =>
            {
                if (!pressed || _syncing) return;
                Engine.SetValue(Features.Drop, value);
                Say($"掉落爽度：{label}（四项概率 {value:0}%）");
            };
            dropRow.AddChild(b);
        }
        drop.AddChild(dropRow);
        _dropSummary = Style.Label("", Style.Muted, 12);
        drop.AddChild(_dropSummary);
        _painters.Add(PaintDrop);
        page.AddChild(WrapCard(drop));

        // ---- 一键预设
        VBoxContainer preset = CardColumn();
        var presetHead = new HBoxContainer();
        presetHead.AddChild(Style.Label("一键预设", Style.Text, 15));
        _presetNow = Style.Label("", Style.Accent, 12);
        _presetNow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _presetNow.HorizontalAlignment = HorizontalAlignment.Right;
        presetHead.AddChild(_presetNow);
        preset.AddChild(presetHead);

        var presetRow = new HBoxContainer();
        presetRow.AddThemeConstantOverride("separation", 10);
        (string Key, string Label, string Tooltip)[] presets =
        {
            (Features.PresetRaw, "原味 · 全部关掉", "刷取强度 1 档、掉落爽度 0%，关闭全部安全开关。"),
            (Features.PresetLight, "轻快 · 轻度加速", "刷取强度 2 档、掉落爽度 20%，关闭安全开关。"),
            (Features.PresetFun, "爽刷 · 拉满上限", "刷取强度 5 档、掉落爽度 50%，打开全部安全开关（仍受代码上限约束）。"),
        };
        foreach (var (key, label, tip) in presets)
        {
            var b = new Button { Text = label, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 40), TooltipText = tip };
            b.Pressed += () =>
            {
                Engine.ApplyPreset(key);
                Refresh();
                Say($"已切换到「{Features.PresetName(key)}」预设。");
            };
            presetRow.AddChild(b);
        }
        preset.AddChild(presetRow);
        Label presetNote = Style.Label("预设只改核心档位与安全开关；额外仓库格数、离线时长和自动出售列表会保留。", Style.Muted, 12);
        presetNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        preset.AddChild(presetNote);
        _painters.Add(() => _presetNow.Text = "当前：" + Features.PresetName(Engine.Preset));
        page.AddChild(WrapCard(preset));

        // ---- 入口卡片
        var entries = new HBoxContainer();
        entries.AddThemeConstantOverride("separation", 10);
        entries.AddChild(EntryButton("战斗安全", () => $"{ActiveIn(Features.CombatSafety)}/{Features.CombatSafety.Length} 已开", () => ShowPage(1)));
        entries.AddChild(EntryButton("偷窃 / 灵巧", () => $"{ActiveIn(Features.RogueSafety)}/{Features.RogueSafety.Length} 已开", () => ShowPage(2)));
        entries.AddChild(EntryButton("更多设置", () => "仓库 · 时间 · 物品", () => ShowPage(5)));
        page.AddChild(entries);
    }

    Button EntryButton(string title, Func<string> detail, Action open)
    {
        var b = new Button { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 54), Alignment = HorizontalAlignment.Left };
        b.Text = title;
        b.Pressed += open;
        var sub = Style.Label("", Style.Muted, 11);
        sub.MouseFilter = Control.MouseFilterEnum.Ignore;
        sub.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        sub.OffsetLeft = 12;
        sub.OffsetTop = -22;
        sub.OffsetBottom = -4;
        b.AddChild(sub);
        _painters.Add(() => sub.Text = detail());
        return b;
    }

    // ================================================================ 页面：战斗 / 偷窃灵巧

    void BuildCombat(VBoxContainer page)
    {
        page.AddChild(Style.Label("战斗安全组：按需勾选，立即生效。「爽刷」预设会把它们全部打开。", Style.Muted, 12));
        _combatSummary = Style.Label("", Style.Muted, 12);
        _combatSummary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        page.AddChild(WrapCard(_combatSummary));
        _painters.Add(() =>
        {
            double s = Engine.GetValue(Features.Power);
            string oneHit = Engine.IsActive("combat.alwaysSucceed") ? " · 必胜已开启（攻击后直接击杀目标）" : "";
            _combatSummary.Text = $"当前联动：伤害 ×{Engine.GetValue("combat.damage"):0} · 命中 ×{Engine.GetValue("combat.accuracy"):0} · 攻击速度 ×{Engine.GetValue("combat.attackSpeed"):0.##} · 最大生命值 ×{s:0} · 怪物重生速度 ×{s:0} · 游戏速度 ×{Engine.GetValue("speed.game"):0.##}{oneHit}";
        });
        foreach (string id in Features.CombatSafety) page.AddChild(ToggleRow(Features.Get(id)));
    }

    void BuildRogue(VBoxContainer page)
    {
        page.AddChild(Style.Label("偷窃与灵巧安全组。必定成功是直接强制成功判定，不是堆概率；关闭后恢复游戏原本的判定。", Style.Muted, 12));
        _rogueSummary = Style.Label("", Style.Muted, 12);
        _rogueSummary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        page.AddChild(WrapCard(_rogueSummary));
        _painters.Add(() => _rogueSummary.Text = $"当前联动：偷窃额外潜行 +{Engine.GetValue("skills.thievingStealth"):0} · 偷窃额外幸运 +{Engine.GetValue("skills.thievingFortune"):0} · 偷窃稀有战利品概率 ×{Engine.GetValue("skills.thievingRareLoot"):0}");

        page.AddChild(Heading("偷窃"));
        foreach (string id in new[] { "skills.noStun", "skills.thievingNoDamage", "skills.thievingAlwaysSucceed" })
            page.AddChild(ToggleRow(Features.Get(id)));
        page.AddChild(Heading("灵巧"));
        foreach (string id in new[] { "skills.agilityNoDamage", "skills.agilityKeepReward", "skills.agilityAlwaysSucceed" })
            page.AddChild(ToggleRow(Features.Get(id)));
    }

    PanelContainer ToggleRow(Feature f)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        var card = new PanelContainer();
        card.AddChild(row);
        var names = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        names.AddThemeConstantOverride("separation", 1);
        Label name = Style.Label(f.En, Style.Text, 14);
        names.AddChild(name);
        if (f.Hint != "")
        {
            Label hint = Style.Label(f.Hint, Style.Muted, 11);
            hint.ClipText = true;
            hint.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            hint.TooltipText = f.Hint;
            hint.MouseFilter = Control.MouseFilterEnum.Pass;
            names.AddChild(hint);
        }
        row.AddChild(names);

        var toggle = new Button { ToggleMode = true, Text = "关", CustomMinimumSize = new Vector2(ValueWidth, 32), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        StyleBoxFlat on = Style.Box(Style.GoodDim, 5, Style.Good, 1, 12, 5);
        toggle.AddThemeStyleboxOverride("pressed", on);
        toggle.AddThemeStyleboxOverride("hover_pressed", on);
        toggle.AddThemeColorOverride("font_pressed_color", Style.Good);
        toggle.AddThemeColorOverride("font_hover_pressed_color", Style.Good);
        toggle.Toggled += pressed =>
        {
            toggle.Text = pressed ? "开" : "关";
            if (!_syncing)
            {
                Engine.SetValue(f.Id, pressed ? 1 : 0);
                Say(f.En + (pressed ? "：已开启" : "：已关闭"));
            }
        };
        row.AddChild(toggle);
        _refreshers.Add(() => { bool active = Engine.IsActive(f.Id); toggle.SetPressedNoSignal(active); toggle.Text = active ? "开" : "关"; });
        _painters.Add(() =>
        {
            bool active = Engine.IsActive(f.Id);
            card.AddThemeStyleboxOverride("panel", active ? s_rowOn : s_rowOff);
            name.AddThemeColorOverride("font_color", active ? Style.Accent : Style.Text);
        });
        return card;
    }

    // ================================================================ 页面：更多

    void BuildMore(VBoxContainer page)
    {
        // ---- 获得物品
        VBoxContainer item = CardColumn();
        item.AddChild(Style.Label("获得物品", Style.Text, 15));
        item.AddChild(Style.Label("只保留这一个快速获取入口。搜索后选择物品，输入数量再添加；物品仍会正常进入仓库。", Style.Muted, 12));
        _giveItem = new PickList<Item>("选择物品", _theme);
        _giveItem.Control.CustomMinimumSize = new Vector2(330, 0);
        _giveItem.Control.TooltipText = "点击后输入名称搜索。物品按仓库分类分组。";
        SpinBox itemAmount = MakeSpin(1, int.MaxValue, 1, 100);
        var itemRow = new HBoxContainer();
        itemRow.AddThemeConstantOverride("separation", 10);
        itemRow.AddChild(_giveItem.Control);
        itemRow.AddChild(itemAmount);
        itemRow.AddChild(MakeButton("添加", () =>
        {
            if (_game == null || _giveItem.Selected is not { } chosen) { Say("请先选择物品。"); return; }
            int count = (int)itemAmount.Value;
            Actions.AddItem(_game, chosen.Value, count);
            Say($"已添加 {count:N0} × {Actions.ItemName(chosen.Value)}");
        }));
        item.AddChild(itemRow);
        page.AddChild(WrapCard(item));

        // ---- 仓库格数 & 离线上限
        VBoxContainer convenience = CardColumn();
        convenience.AddChild(Style.Label("仓库与离线时长", Style.Text, 15));
        convenience.AddChild(NumberRow(Features.Get("bank.slots")));
        convenience.AddChild(NumberRow(Features.Get("speed.offlineHours")));
        page.AddChild(WrapCard(convenience));

        // ---- 跳过时间
        VBoxContainer skip = CardColumn();
        skip.AddChild(Style.Label("跳过时间", Style.Text, 15));
        skip.AddChild(Style.Label("按“关闭游戏”的方式结算一次离线进度；单次最多 24 小时，代码强制夹紧。", Style.Muted, 12));
        var skipRow = new HBoxContainer();
        skipRow.AddThemeConstantOverride("separation", 10);
        _skipPick = new OptionButton { CustomMinimumSize = new Vector2(180, 0) };
        foreach (string h in new[] { "1 小时", "2 小时", "4 小时", "8 小时", "12 小时", "24 小时" }) _skipPick.AddItem(h);
        _skipPick.Select(3);
        skipRow.AddChild(_skipPick);
        skipRow.AddChild(MakeButton("执行并关闭", () =>
        {
            if (_game == null) return;
            double[] hours = { 1, 2, 4, 8, 12, 24 };
            double pick = hours[Math.Clamp(_skipPick.Selected, 0, hours.Length - 1)];
            Actions.RunOfflineHours(_game, Math.Min(pick, Features.MaxSkipHours));
            Hide();
        }));
        skip.AddChild(skipRow);
        page.AddChild(WrapCard(skip));

        // ---- 自动出售
        VBoxContainer auto = CardColumn();
        auto.AddChild(Style.Label("自动出售", Style.Text, 15));
        auto.AddChild(Style.Label("列表中的物品会从仓库自动出售（约每秒检查一次）。", Style.Muted, 12));
        _autoSellAdd = new PickList<Item>("选择要出售的物品", _theme);
        _autoSellAdd.Control.CustomMinimumSize = new Vector2(300, 0);
        _autoSellPick = new OptionButton { CustomMinimumSize = new Vector2(220, 0), FitToLongestItem = false, ClipText = true, TooltipText = "当前正在自动出售的物品。" };
        var autoRow = new HBoxContainer();
        autoRow.AddThemeConstantOverride("separation", 10);
        autoRow.AddChild(_autoSellAdd.Control);
        autoRow.AddChild(MakeButton("加入", () =>
        {
            if (_autoSellAdd.Selected is not { } chosen) { Say("请先选择要自动出售的物品。"); return; }
            AutoSell.Add(chosen.Value);
            RefreshAutoSell();
            Repaint();
            Say($"自动出售：已加入 {Actions.ItemName(chosen.Value)}。");
        }));
        autoRow.AddChild(_autoSellPick);
        autoRow.AddChild(MakeButton("移除", () =>
        {
            if (_autoSellPick.Selected < 0 || _autoSellPick.Selected >= _autoSellItems.Count) return;
            string name = Actions.ItemName(_autoSellItems[_autoSellPick.Selected]);
            AutoSell.Remove(_autoSellItems[_autoSellPick.Selected]);
            RefreshAutoSell();
            Repaint();
            Say($"自动出售：已移除 {name}。");
        }));
        auto.AddChild(autoRow);
        page.AddChild(WrapCard(auto));

        // ---- 掉落爽度说明（只读）
        VBoxContainer caps = CardColumn();
        caps.AddChild(Style.Label("数值上限", Style.Text, 15));
        Label capText = Style.Label("刷取强度 1–5 档；掉落爽度 0%–50% 六档；伤害、命中、攻击速度、生命值、重生速度、奖励等倍率最高 ×5；战斗必胜与必定成功直接强制判定，不依赖高倍率；单次跳过时间最多 24 小时；额外仓库最多 10,000 格。手动修改存档或 settings.json 也会被重新夹紧。", Style.Muted, 12);
        capText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        caps.AddChild(capText);
        page.AddChild(WrapCard(caps));
    }

    HBoxContainer NumberRow(Feature f)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var names = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        names.AddThemeConstantOverride("separation", 1);
        names.AddChild(Style.Label(f.En, Style.Text, 13));
        if (f.Hint != "") names.AddChild(Style.Label(f.Hint, Style.Muted, 11));
        row.AddChild(names);

        var slider = new HSlider { MinValue = f.Min, MaxValue = f.Max, Step = f.Step, CustomMinimumSize = new Vector2(220, 16), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        SpinBox spin = MakeSpin(f.Min, f.Max, f.Step, f.Off, f.Suffix, 110);
        slider.ExpEdit = f.Max >= 100;
        void Put(double v)
        {
            bool was = _syncing; _syncing = true; slider.Value = v; spin.Value = v; _syncing = was;
        }
        bool dragging = false;
        slider.DragStarted += () => dragging = true;
        slider.DragEnded += _ => { dragging = false; Engine.SetValue(f.Id, slider.Value); };
        slider.ValueChanged += v => { if (_syncing) return; _syncing = true; spin.Value = v; _syncing = false; if (!dragging) Engine.SetValue(f.Id, v); };
        spin.ValueChanged += v => { if (_syncing) return; _syncing = true; slider.Value = v; _syncing = false; Engine.SetValue(f.Id, v); };
        _refreshers.Add(() => Put(Engine.GetValue(f.Id)));
        row.AddChild(slider);
        row.AddChild(spin);
        return row;
    }

    // ================================================================ 掉落过滤

    static readonly string[] RuleNames = { "保留", "出售", "销毁" };
    static readonly Color[] RuleColors = { Style.Muted, Style.Good, Style.Bad };

    void BuildLoot(VBoxContainer page)
    {
        Label intro = Style.Label("决定怪物和地牢掉落物的去向。只处理本次掉落，仓库里已有的物品不受影响；双击条目切换 保留 / 出售 / 销毁。", Style.Muted, 12);
        intro.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        page.AddChild(intro);

        var filters = new HBoxContainer();
        filters.AddThemeConstantOverride("separation", 10);
        _lootSearch = new LineEdit { PlaceholderText = "搜索掉落物...", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClearButtonEnabled = true };
        _lootSearch.TextChanged += _ => RefreshLoot();
        _lootShow = new OptionButton { CustomMinimumSize = new Vector2(230, 0) };
        _lootShow.AddItem("全部掉落");
        _lootShow.AddItem("当前怪物的掉落");
        _lootShow.AddItem("仅已设规则的物品");
        _lootShow.ItemSelected += _ => RefreshLoot();
        filters.AddChild(_lootSearch);
        filters.AddChild(_lootShow);
        page.AddChild(filters);

        _lootTree = new Tree
        {
            Columns = 2, HideRoot = true, SelectMode = Tree.SelectModeEnum.Multi, ColumnTitlesVisible = true,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 200),
        };
        _lootTree.SetColumnTitle(0, "物品");
        _lootTree.SetColumnTitle(1, "掉落时");
        _lootTree.SetColumnTitleAlignment(0, HorizontalAlignment.Left);
        _lootTree.SetColumnTitleAlignment(1, HorizontalAlignment.Left);
        _lootTree.SetColumnExpand(0, true);
        _lootTree.SetColumnExpand(1, false);
        _lootTree.SetColumnCustomMinimumWidth(1, 160);
        _lootTree.ItemActivated += () =>
        {
            TreeItem? picked = _lootTree.GetSelected();
            if (picked == null) return;
            Item item = _lootShown[(int)picked.GetMetadata(0)];
            SetLootRule(new[] { item }, (LootRule)(((int)LootFilter.Get(item) + 1) % 3));
        };
        page.AddChild(_lootTree);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 10);
        actions.AddChild(Style.Label("选中项：", Style.Muted));
        actions.AddChild(MakeButton("保留", () => SetLootRule(SelectedLoot(), LootRule.Keep)));
        actions.AddChild(MakeButton("掉落时出售", () => SetLootRule(SelectedLoot(), LootRule.Sell)));
        actions.AddChild(MakeButton("掉落时销毁", () => SetLootRule(SelectedLoot(), LootRule.Destroy)));
        actions.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        actions.AddChild(MakeButton("清除全部规则", () =>
        {
            LootFilter.Clear();
            RefreshLoot();
            Repaint();
            Say("掉落过滤：所有掉落恢复为保留。");
        }));
        page.AddChild(actions);

        _lootStats = Style.Label("", Style.Muted, 12);
        page.AddChild(_lootStats);
    }

    List<Item> SelectedLoot()
    {
        var picked = new List<Item>();
        for (TreeItem? row = _lootTree.GetNextSelected(null); row != null; row = _lootTree.GetNextSelected(row))
            picked.Add(_lootShown[(int)row.GetMetadata(0)]);
        return picked;
    }

    void SetLootRule(IReadOnlyCollection<Item> items, LootRule rule)
    {
        if (items.Count == 0) { Say("请先在列表中选中一个或多个物品。"); return; }
        LootFilter.Set(items, rule);
        RefreshLoot(items);
        Repaint();
        string what = items.Count == 1 ? Actions.ItemName(items.First()) : $"{items.Count} 件物品";
        Say($"掉落过滤：{what} → {RuleNames[(int)rule]}");
    }

    void RefreshLoot() => RefreshLoot(null);

    void RefreshLoot(IReadOnlyCollection<Item>? keepSelected)
    {
        if (_game == null) return;
        IEnumerable<Item> list = _droppable;
        string note = "";
        if (_lootShow.Selected == 1)
        {
            var (enemy, drops) = LootFilter.CurrentEnemy(_game);
            list = list.Where(drops.Contains);
            note = (enemy == "" ? "战斗中没有选中怪物。" : $"显示 {enemy} 的掉落。") + "  ";
        }
        else if (_lootShow.Selected == 2) list = list.Where(i => LootFilter.Get(i) != LootRule.Keep);
        string text = _lootSearch.Text.Trim();
        if (text != "") list = list.Where(i => Actions.ItemName(i).Contains(text, StringComparison.OrdinalIgnoreCase));
        _lootShown = list.ToList();

        _lootTree.Clear();
        TreeItem root = _lootTree.CreateItem();
        for (int i = 0; i < _lootShown.Count; i++)
        {
            Item item = _lootShown[i];
            int rule = (int)LootFilter.Get(item);
            TreeItem row = _lootTree.CreateItem(root);
            row.SetText(0, Actions.ItemName(item));
            row.SetIcon(0, item.Icon);
            row.SetIconMaxWidth(0, 22);
            row.SetMetadata(0, i);
            row.SetText(1, RuleNames[rule]);
            row.SetCustomColor(1, RuleColors[rule]);
            row.SetSelectable(1, false);
            if (keepSelected != null && keepSelected.Contains(item)) row.Select(0);
        }
        _lootNote = note;
        UpdateLootStats();
    }

    void UpdateLootStats() =>
        _lootStats.Text = _lootNote + $"显示 {_lootShown.Count}/{_droppable.Count} 件 · 已设规则 {LootFilter.Count} 条 · 本次角色打开的会话：已出售 {LootFilter.Sold:N0}、已销毁 {LootFilter.Destroyed:N0}";

    // ================================================================ 材料

    void BuildMaterials(VBoxContainer page)
    {
        Label intro = Style.Label("选择不再需要的材料：标记为“不需要”后，所有配方和物品升级都不再要求它（例如炼金不要瓶子、青铜不要煤）。双击条目切换。", Style.Muted, 12);
        intro.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        page.AddChild(intro);

        var filters = new HBoxContainer();
        filters.AddThemeConstantOverride("separation", 10);
        _matSearch = new LineEdit { PlaceholderText = "搜索材料...", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClearButtonEnabled = true };
        _matSearch.TextChanged += _ => RefreshMaterials();
        _matShow = new OptionButton { CustomMinimumSize = new Vector2(230, 0) };
        _matShow.AddItem("全部材料（使用最多的在前）");
        _matShow.AddItem("只看不需要的");
        _matShow.ItemSelected += _ => RefreshMaterials();
        filters.AddChild(_matSearch);
        filters.AddChild(_matShow);
        page.AddChild(filters);

        _matTree = new Tree
        {
            Columns = 3, HideRoot = true, SelectMode = Tree.SelectModeEnum.Multi, ColumnTitlesVisible = true,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 200),
        };
        _matTree.SetColumnTitle(0, "材料");
        _matTree.SetColumnTitle(1, "被要求于");
        _matTree.SetColumnTitle(2, "状态");
        for (int column = 0; column < 3; column++) _matTree.SetColumnTitleAlignment(column, HorizontalAlignment.Left);
        _matTree.SetColumnExpand(0, true);
        _matTree.SetColumnExpand(1, false);
        _matTree.SetColumnExpand(2, false);
        _matTree.SetColumnCustomMinimumWidth(1, 140);
        _matTree.SetColumnCustomMinimumWidth(2, 120);
        _matTree.ItemActivated += () =>
        {
            TreeItem? picked = _matTree.GetSelected();
            if (picked == null) return;
            Item item = _matShown[(int)picked.GetMetadata(0)].Item;
            SetMaterials(new[] { item }, !Unneeded.IsRemoved(item));
        };
        page.AddChild(_matTree);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 10);
        actions.AddChild(Style.Label("选中项：", Style.Muted));
        actions.AddChild(MakeButton("设为不需要", () => SetMaterials(SelectedMaterials(), true)));
        actions.AddChild(MakeButton("恢复需要", () => SetMaterials(SelectedMaterials(), false)));
        actions.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        actions.AddChild(MakeButton("全部恢复需要", () =>
        {
            Unneeded.Clear();
            RefreshMaterials();
            Repaint();
            Say("材料：所有配方重新要求全部材料。");
        }));
        page.AddChild(actions);

        _matStats = Style.Label("", Style.Muted, 12);
        page.AddChild(_matStats);
    }

    List<Item> SelectedMaterials()
    {
        var picked = new List<Item>();
        for (TreeItem? row = _matTree.GetNextSelected(null); row != null; row = _matTree.GetNextSelected(row))
            picked.Add(_matShown[(int)row.GetMetadata(0)].Item);
        return picked;
    }

    public bool PickMaterial(string name)
    {
        TreeItem? root = _matTree.GetRoot();
        for (TreeItem? row = root?.GetFirstChild(); row != null; row = row.GetNext())
        {
            bool mine = row.GetText(0) == name;
            if (mine) row.Select(0); else row.Deselect(0);
        }
        return SelectedMaterials().Count == 1;
    }

    void SetMaterials(IReadOnlyCollection<Item> items, bool removed)
    {
        if (items.Count == 0) { Say("请先在列表中选中一个或多个材料。"); return; }
        Unneeded.Set(items, removed);
        RefreshMaterials(items);
        Repaint();
        string what = items.Count == 1 ? Actions.ItemName(items.First()) : $"{items.Count} 种材料";
        Say(removed ? $"材料：{what} → 所有配方都不再需要它。" : $"材料：{what} → 已恢复需要。");
    }

    void RefreshMaterials() => RefreshMaterials(null);

    void RefreshMaterials(IReadOnlyCollection<Item>? keepSelected)
    {
        if (_game == null) return;
        IEnumerable<(Item Item, int Uses)> list = Unneeded.Materials;
        if (_matShow.Selected == 1) list = list.Where(m => Unneeded.IsRemoved(m.Item));
        string text = _matSearch.Text.Trim();
        if (text != "") list = list.Where(m => Actions.ItemName(m.Item).Contains(text, StringComparison.OrdinalIgnoreCase));
        _matShown.Clear();
        _matShown.AddRange(list);

        _matTree.Clear();
        TreeItem root = _matTree.CreateItem();
        for (int i = 0; i < _matShown.Count; i++)
        {
            var (item, uses) = _matShown[i];
            bool removed = Unneeded.IsRemoved(item);
            TreeItem row = _matTree.CreateItem(root);
            row.SetText(0, Actions.ItemName(item));
            row.SetIcon(0, item.Icon);
            row.SetIconMaxWidth(0, 22);
            row.SetMetadata(0, i);
            row.SetText(1, uses == 1 ? "1 个配方" : $"{uses} 个配方");
            row.SetCustomColor(1, Style.Muted);
            row.SetSelectable(1, false);
            row.SetText(2, removed ? "不需要" : "需要");
            row.SetCustomColor(2, removed ? Style.Good : Style.Muted);
            row.SetSelectable(2, false);
            if (keepSelected != null && keepSelected.Contains(item)) row.Select(0);
        }
        _matStats.Text = $"显示 {_matShown.Count}/{Unneeded.Materials.Count} 种材料 · 已设不需要 {Unneeded.Count} 种";
    }

    // ================================================================ 公共框架

    VBoxContainer AddPage(int index, Func<int>? count, bool scroll = true)
    {
        string title = PageTitles[index];
        var page = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        page.AddThemeConstantOverride("separation", 6);
        Control host = page;
        if (scroll)
        {
            var scroller = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            scroller.AddChild(page);
            host = scroller;
        }
        host.Visible = false;
        _pages.AddChild(host);

        int pageIndex = _sections.Count;
        var button = new Button { Text = title, ToggleMode = true, ButtonGroup = _navGroup, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(0, 40) };
        StyleBoxFlat chosen = Style.Box(Style.Card, 6, Style.Accent, 0, 15, 8);
        chosen.BorderWidthLeft = 3;
        button.AddThemeStyleboxOverride("normal", Style.Box(Style.Sidebar, 6, Style.Sidebar, 0, 15, 8));
        button.AddThemeStyleboxOverride("hover", Style.Box(Style.Card, 6, Style.Line, 0, 15, 8));
        button.AddThemeStyleboxOverride("pressed", chosen);
        button.AddThemeStyleboxOverride("hover_pressed", chosen);
        button.Pressed += () => ShowPage(pageIndex);
        var badge = Style.Label("", Style.Accent, 12);
        badge.MouseFilter = Control.MouseFilterEnum.Ignore;
        badge.HorizontalAlignment = HorizontalAlignment.Right;
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        badge.OffsetRight = -12;
        button.AddChild(badge);
        _nav.AddChild(button);

        _sections.Add(new Section { Title = title, Page = host, Button = button, Badge = badge, Count = count });
        return page;
    }

    static VBoxContainer CardColumn()
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        return column;
    }

    static PanelContainer WrapCard(Control content)
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", Style.Surface());
        card.AddChild(content);
        return card;
    }

    static PanelContainer WrapCard(VBoxContainer content)
    {
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", Style.Surface());
        // Give the inner column the padding that Surface() already provides, so text does not touch the frame.
        card.AddChild(content);
        return card;
    }

    static PanelContainer ToolRow(string name, params Control[] controls)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(new Label { Text = name, CustomMinimumSize = new Vector2(ToolNameWidth, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        foreach (Control c in controls) row.AddChild(c);
        return WrapCard(row);
    }

    static Label Heading(string text)
    {
        Label label = Style.Label(text, Style.Muted, 12);
        label.CustomMinimumSize = new Vector2(0, 24);
        label.VerticalAlignment = VerticalAlignment.Bottom;
        return label;
    }

    static SpinBox MakeSpin(double min, double max, double step, double value, string suffix = "", float width = ValueWidth) =>
        new() { MinValue = min, MaxValue = max, Step = step, Value = value, Suffix = suffix, CustomMinimumSize = new Vector2(width, 0), SelectAllOnFocus = true };

    static Button MakeButton(string text, Action onPressed)
    {
        var b = new Button { Text = text };
        b.Pressed += onPressed;
        return b;
    }

    static string CloseText
    {
        get
        {
            string label = CheatMenuMod.Instance?.Key.Label ?? "F8";
            return label == "" ? "关闭" : $"关闭  ({label})";
        }
    }

    Button ResetAllButton()
    {
        string idle = "恢复原味";
        var button = new Button { Text = idle };
        bool armed = false;
        button.Pressed += () =>
        {
            if (!armed)
            {
                armed = true;
                button.Text = "再点一次确认";
                _tree.CreateTimer(3).Timeout += () => { armed = false; if (GodotObject.IsInstanceValid(button)) button.Text = idle; };
                return;
            }
            armed = false;
            button.Text = idle;
            Engine.ResetAll();
            Refresh();
            Say("已恢复原味：核心档位回到 1 档 / 0%，安全开关全部关闭。");
        };
        return button;
    }

    void Commit(Feature f, double value)
    {
        Engine.SetValue(f.Id, value);
        Say($"{f.En}：{Engine.GetValue(f.Id):0.##}{f.Suffix}");
    }

    static int ActiveIn(IEnumerable<string> ids) => ids.Count(Engine.IsActive);

    void Say(string text) => _status.Text = text;

    public void Show(Game game)
    {
        _close.Text = CloseText;
        if (!ReferenceEquals(_game, game))
        {
            _game = game;
            _items = Actions.Items(game);
            _droppable = LootFilter.Droppable(game);
        }
        List<PickEntry<Item>> picks = ItemPicks.For(game, _items);
        _giveItem.SetEntries(picks);
        _autoSellAdd.SetEntries(picks);
        RefreshAutoSell();
        RefreshLoot();
        RefreshMaterials();
        _character.Text = Engine.Character;
        Say("");
        Refresh();
        _layer.Visible = true;
    }

    public int GiveItemCount => _giveItem.Count;
    public List<string> GiveItemSearch(string text) { _giveItem.SetFilter(text); return _giveItem.VisibleKeys; }
    public List<string> GiveItemGroups => _giveItem.VisibleGroups;
    public void OpenGiveItem() => _giveItem.Open();
    public Rect2I GiveItemPopup => _giveItem.PopupRect;
    public bool PickAutoSell(string itemId) => _autoSellAdd.Pick(itemId);
    public string AutoSellChoice => _autoSellAdd.ButtonText;

    public void Hide()
    {
        _giveItem.Close();
        _autoSellAdd.Close();
        _layer.Visible = false;
        Settings.Flush();
    }

    public void ShowPage(int index)
    {
        if (index < 0 || index >= _sections.Count) return;
        for (int i = 0; i < _sections.Count; i++)
        {
            _sections[i].Page.Visible = i == index;
            _sections[i].Button.SetPressedNoSignal(i == index);
        }
    }

    public void Refresh()
    {
        _syncing = true;
        foreach (Action r in _refreshers) r();
        _syncing = false;
        Repaint();
    }

    public void Pulse()
    {
        if (!Visible) return;
        UpdateLootStats();
    }

    void Repaint()
    {
        foreach (Action p in _painters) p();
        foreach (Section s in _sections)
        {
            int count = s.Count?.Invoke() ?? 0;
            s.Badge.Text = count > 0 ? count.ToString() : "";
        }
    }

    void RefreshAutoSell()
    {
        _autoSellItems = _items.Where(i => AutoSell.Ids.Contains(i.Id)).ToList();
        _autoSellPick.Clear();
        foreach (string n in _autoSellItems.Select(Actions.ItemName)) _autoSellPick.AddItem(n);
        if (_autoSellPick.ItemCount > 0) _autoSellPick.Select(0);
    }
}
