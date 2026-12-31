using System;
using System.Collections.Generic;
using System.Linq;
using CheatMenu;
using Godot;

namespace OneStyle;

/// <summary>
/// The window: four cards on top (Off, Melee, Ranged, Magic), then the class's title and tier with the bonuses it
/// gives now and at the next tier, and what the class opens. A click on a card changes the class at once.
/// </summary>
public sealed class ClassWindow
{
    readonly CanvasLayer _layer = new() { Layer = 118, Name = "OneStyle", Visible = false };
    readonly PanelContainer _panel;
    readonly Dictionary<Class, Button> _cards = new();
    readonly VBoxContainer _body = new();
    readonly Button _close;
    readonly Button _classTab, _elitesTab, _settingsTab;
    Control _cardsRow = null!;
    bool _elitesPage, _settingsPage;

    /// <summary>The Class page (false) or the Elites page (true); also for tests.</summary>
    public void ShowPage(bool elites) => Show(elites, false);

    /// <summary>The Settings page (0.6.0): the chances and Ember, for every character; also for tests.</summary>
    public void ShowSettings() => Show(false, true);

    void Show(bool elites, bool settings)
    {
        _elitesPage = elites;
        _settingsPage = settings;
        _classTab.SetPressedNoSignal(!elites && !settings);
        _elitesTab.SetPressedNoSignal(elites);
        _settingsTab.SetPressedNoSignal(settings);
        _cardsRow.Visible = !elites && !settings;
        Repaint();
    }
    double _clock;
    string _signature = "";

    public bool Visible => _layer.Visible;

    /// <summary>For tests: the card of a class (pressing it is the player's click).</summary>
    public Button Card(Class c) => _cards[c];
    /// <summary>For tests: all text shown under the cards.</summary>
    public string BodyText => string.Join(" | ", Labels(_body).Select(l => l.Text).Where(t => t != ""));

    static IEnumerable<Label> Labels(Node n)
    {
        foreach (Node c in n.GetChildren())
        {
            if (c is Label l) yield return l;
            foreach (Label inner in Labels(c)) yield return inner;
        }
    }

    static Texture2D? Tex(string path)
    {
        try { return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null; } catch { return null; }
    }

    static Texture2D? IconOf(Class c) => c switch
    {
        Class.Melee => Tex("res://Assets/Icons/Attack.png"),
        Class.Ranged => Tex("res://Assets/Icons/Ranged.png"),
        Class.Magic => Tex("res://Assets/Icons/Magic.png"),
        _ => null,
    };

    static string Blurb(Class c) => c switch
    {
        Class.Melee => Localize.T("Swords, axes and maces. Attack and Strength carry you."),
        Class.Ranged => Localize.T("Bows, crossbows and throwing weapons. Ranged carries you."),
        Class.Magic => Localize.T("Staves and spells. Magic carries you."),
        _ => Localize.T("The game as it is: every style counts."),
    };

    public ClassWindow(SceneTree tree)
    {
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        shade.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Hide(); };
        _layer.AddChild(shade);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(center);

        _panel = new PanelContainer { CustomMinimumSize = new Vector2(820, 0), Theme = Localize.ThemeFor(Style.Build()) };
        StyleBoxFlat frame = Style.PanelFrame();
        frame.SetContentMarginAll(16);
        _panel.AddThemeStyleboxOverride("panel", frame);
        center.AddChild(_panel);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 12);
        _panel.AddChild(root);

        // ---- header
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 10);
        Label title = Style.Label(Localize.T("ONE STYLE"), Style.Accent, 20);
        header.AddChild(title);
        Label sub = Style.Label(Localize.T("Play the whole game with one combat style. You can change it at any time."), Style.Muted, 13);
        sub.VerticalAlignment = VerticalAlignment.Center;
        sub.SizeFlagsVertical = Control.SizeFlags.Fill;
        header.AddChild(sub);
        header.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        // the two pages: the class, and the elites (Champion and Unique monsters)
        _classTab = new Button { Text = Localize.T("Class"), ToggleMode = true, ButtonPressed = true, FocusMode = Control.FocusModeEnum.None };
        _elitesTab = new Button { Text = Localize.T("Elites"), ToggleMode = true, FocusMode = Control.FocusModeEnum.None };
        _settingsTab = new Button { Text = Localize.T("Settings"), ToggleMode = true, FocusMode = Control.FocusModeEnum.None };
        _classTab.Pressed += () => ShowPage(false);
        _elitesTab.Pressed += () => ShowPage(true);
        _settingsTab.Pressed += ShowSettings;
        header.AddChild(_classTab);
        header.AddChild(_elitesTab);
        header.AddChild(_settingsTab);
        _close = new Button { Text = Localize.T("Close") };
        _close.Pressed += Hide;
        header.AddChild(_close);
        root.AddChild(header);

        // ---- the four cards
        var cards = new HBoxContainer();
        cards.AddThemeConstantOverride("separation", 10);
        foreach (Class c in new[] { Class.None, Class.Melee, Class.Ranged, Class.Magic })
        {
            var card = new Button
            {
                ToggleMode = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 118),
                TooltipText = Blurb(c), FocusMode = Control.FocusModeEnum.None,
            };
            var inside = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            inside.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            inside.OffsetLeft = 10;
            inside.OffsetRight = -10;
            inside.AddThemeConstantOverride("separation", 4);
            var icon = new TextureRect
            {
                Texture = IconOf(c), CustomMinimumSize = new Vector2(40, 40), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            };
            inside.AddChild(icon);
            Label name = Style.Label(Classes.Name(c), Style.Text, 17);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.MouseFilter = Control.MouseFilterEnum.Ignore;
            inside.AddChild(name);
            Label blurb = Style.Label(Blurb(c), Style.Muted, 11);
            blurb.HorizontalAlignment = HorizontalAlignment.Center;
            blurb.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            blurb.MouseFilter = Control.MouseFilterEnum.Ignore;
            inside.AddChild(blurb);
            card.AddChild(inside);
            Class picked = c;
            card.Pressed += () => { Patches.Set(picked); Repaint(); };
            _cards[c] = card;
            cards.AddChild(card);
        }
        root.AddChild(cards);
        _cardsRow = cards;

        _body.AddThemeConstantOverride("separation", 8);
        _body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        // Since 0.2 the text below the cards is longer than a small screen: it scrolls.
        _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _scroll.AddChild(_body);
        root.AddChild(_scroll);

        tree.Root.AddChild(_layer);
        _tree = tree;
    }

    readonly ScrollContainer _scroll;
    readonly SceneTree _tree;

    /// <summary>The scrolling part as tall as the screen allows (the header and the cards take about 300 pixels).</summary>
    void FitHeight() =>
        _scroll.CustomMinimumSize = new Vector2(0, Math.Clamp(_tree.Root.GetVisibleRect().Size.Y - 330, 240, 620));

    public void Show()
    {
        _close.Text = OneStyleMod.Instance?.Key.With(Localize.T("Close")) ?? Localize.T("Close");
        _layer.Visible = true;
        RareItems.HideNote();   // the note covers the top of this window, and the window says the same
        FitHeight();
        Repaint();
    }

    public void Hide() => _layer.Visible = false;

    /// <summary>Called every frame by the mod: once a second, follow the levels.</summary>
    public void Tick(double delta)
    {
        if (!_layer.Visible) return;
        _clock += delta;
        if (_clock < 1) return;
        _clock = 0;
        if (Signature() != _signature) Repaint();
    }

    static string Signature() => $"{Patches.Current}|{Patches.ClassLevel}|{Patches.Tier}|{Patches.MappedLevels}|{Patches.Problems.Count}|{Rings.Problems.Count}|{RareItems.Problems.Count}|{RareItems.Data.NormalPending.Count}|{Patches.EquivalentsActive.Count}|{Elites.Progress.Ember}|{Elites.Progress.Trophies}|{Elites.Progress.Recent.Count}|{Elites.Tier}|{Elites.Progress.Marked}|{Tuning.Version}|{Tuning.Problem}|{string.Join(";", UniquePowers.StatusLines())}";

    void Repaint()
    {
        _signature = Signature();
        Class c = Patches.Current;
        foreach (var (cls, card) in _cards)
        {
            card.SetPressedNoSignal(cls == c);
            card.AddThemeStyleboxOverride("normal", Style.Box(cls == c ? Style.AccentDim : Style.Card, 6, cls == c ? Style.Accent : Style.Line, 1, 8, 8));
            card.AddThemeStyleboxOverride("pressed", Style.Box(Style.AccentDim, 6, Style.Accent, 2, 8, 8));
            card.AddThemeStyleboxOverride("hover", Style.Box(cls == c ? Style.AccentDim : Style.ControlHover, 6, Style.Accent, 1, 8, 8));
        }
        foreach (Node n in _body.GetChildren()) { _body.RemoveChild(n); n.QueueFree(); }
        if (RareItems.SafeMode)
        {
            // first on both pages: the note on the screen sends the player here
            var warn = new PanelContainer();
            warn.AddThemeStyleboxOverride("panel", Style.Box(new Color(0.16f, 0.05f, 0.05f), 6, Style.Bad, 2, 14, 10));
            var wv = new VBoxContainer();
            wv.AddThemeConstantOverride("separation", 4);
            wv.AddChild(Text(Localize.T("Rare items rest for this character"), Style.Bad, 16));
            wv.AddChild(Text(RareItems.SafeNote, Style.Text, 13));
            wv.AddChild(Text(Localize.T("What to do: update One Style (and the game's other mods), then open this character again. Until then nothing of "
                             + "yours is changed or sold, and no rare items drop for this character."), Style.Muted, 12));
            warn.AddChild(wv);
            _body.AddChild(warn);
        }
        if (_elitesPage)
        {
            ElitesPage();
            return;
        }
        if (_settingsPage)
        {
            SettingsPage();
            return;
        }

        if (c == Class.None)
        {
            _body.AddChild(Text(Localize.T("No class chosen: the game plays as usual. Pick Melee, Ranged or Magic above."), Style.Muted, 14));
            _body.AddChild(RingSection());
            return;
        }

        int level = Patches.ClassLevel, tier = Patches.Tier;
        string skill = c == Class.Melee ? Localize.T("Attack / Strength") : Classes.Name(c);

        // ---- title and tier
        var titleCard = Section();
        var tv = new VBoxContainer();
        tv.AddThemeConstantOverride("separation", 4);
        tv.AddChild(Text(Localize.F("{0}  ·  阶位 {1}/5  ·  职业等级 {2}（{3}）", Classes.Title(c, tier), tier, level, skill), Style.Accent, 17));
        int? next = Classes.TierLevels.Cast<int?>().FirstOrDefault(t => t > level);
        tv.AddChild(Text(next is int n2
            ? Localize.F("下一阶位在 {0} 级：{1}。", n2, Classes.Title(c, tier + 1))
            : Localize.T("Highest tier reached."), Style.Muted, 13));
        var bar = new ProgressBar { MinValue = 0, MaxValue = 5, Value = tier, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
        bar.AddThemeStyleboxOverride("background", Style.Box(Style.Field, 4));
        bar.AddThemeStyleboxOverride("fill", Style.Box(Style.Accent, 4));
        tv.AddChild(bar);
        List<string> now = Patches.PerkLines(c, tier).ToList();
        tv.AddChild(Text(now.Count > 0 ? Localize.T("Now: ") + string.Join(",  ", now) : Localize.T("No tier bonus yet: the first comes at level 20."), Style.Good, 13));
        if (tier < 5) tv.AddChild(Text(Localize.T("Next tier: ") + string.Join(",  ", Patches.PerkLines(c, tier + 1)), Style.Muted, 13));
        titleCard.AddChild(tv);
        _body.AddChild(titleCard);

        // ---- what the class opens
        var open = Section();
        var ov = new VBoxContainer();
        ov.AddThemeConstantOverride("separation", 3);
        ov.AddChild(Text(Localize.T("What your class opens"), Style.Text, 15));
        string style = Classes.Name(c).ToLowerInvariant();
        ov.AddChild(Bullet(Localize.F("免疫{0}的怪物可以用{0}击中：风之流浪者、融合体、血之圣所。", Classes.Name(c))));
        ov.AddChild(Bullet(Localize.T("The combat triangle is off for your class: no penalty and no bonus against any monster.")));
        ov.AddChild(Bullet(Localize.F("要求其他风格的荒诞任务目标和怪物也接受{0}（例如第一个主线任务的射箭靶）。", Classes.Name(c))));
        ov.AddChild(Bullet(Localize.F("{0} 项要求其他风格等级的条件改为读取你的{1}等级：战斗配装、扒窃干扰、"
                           + "战斗星象、物品升级、徒手狩猎、戒指和护符"
                           + (c == Class.Ranged ? "，以及同时要求力量的弩和投掷锤。" : "。"), Patches.MappedLevels, skill)));
        if (c is Class.Melee or Class.Ranged) ov.AddChild(Bullet(Localize.T("Your Defence counts in full when you dodge spells (the game uses Magic for 70% of it).")));
        ov.AddChild(Text(Localize.T("Weapons and armour of other styles keep their own requirements. Nothing of the class is written into your save."), Style.Muted, 12));
        open.AddChild(ov);
        _body.AddChild(open);

        // ---- equal footing (0.2)
        var fair = Section();
        var fv = new VBoxContainer();
        fv.AddThemeConstantOverride("separation", 3);
        fv.AddChild(Text(Localize.T("Equal footing"), Style.Text, 15));
        fv.AddChild(Bullet(Localize.F("弱点：面对每只怪物，你的{0}架势只需对抗它所有风格中最低的闪避。", Classes.Name(c))));
        if (c is Class.Melee or Class.Ranged) fv.AddChild(Bullet(Localize.T("元素优势：对带有元素的怪物最大命中 +15%，如同使用克制法术的法师。")));
        if (c == Class.Melee) fv.AddChild(Bullet(Localize.T("Attack and Strength share their XP: whatever one gains, the other gains too.")));
        fv.AddChild(Bullet(c switch
        {
            Class.Melee => Localize.T("Class identity: 3% lifesteal with melee."),
            Class.Ranged => Localize.T("Class identity: +5% critical hit chance and +25% critical damage with ranged, and +30 light."),
            _ => Localize.T("Class identity: +3 ward and 25% chance of double ward damage with magic, and +30 light."),
        }));
        if (c is Class.Ranged or Class.Magic)
        {
            fv.AddChild(Bullet(Localize.F("宠物 Fen 和 Bruno 可以从你的{0}经验中掉落。", Classes.Name(c))));
            fv.AddChild(Bullet(Localize.F("你的{0}公会等级 3-5 与星座会给予近战从攻击和力量公会及其星座获得的效果。", Classes.Name(c))));
            fv.AddChild(Text(Patches.EquivalentsActive.Count > 0 ? Localize.T("Earned: ") + string.Join(";  ", Patches.EquivalentsActive) : Localize.T("Earned: none yet."), Style.Good, 12));
        }
        fair.AddChild(fv);
        _body.AddChild(fair);
        _body.AddChild(RingSection());

        if (Patches.Problems.Count > 0)
            _body.AddChild(Text(Localize.T("Not working with this game version: ") + string.Join("; ", Patches.Problems), Style.Bad, 12));
    }

    // ================================================================ the Settings page (0.6.0)

    /// <summary>What a setting gives now, in the numbers a player knows (it follows the slider while it moves).</summary>
    static string Effect(Tuning.Setting s)
    {
        string Places(bool unique)
        {
            if ((unique ? Tuning.UniqueChance : Tuning.ChampionChance) <= 0) return unique ? Localize.T("No Uniques.") : Localize.T("No Champions.");
            return Elites.ChancesText(unique) + ".";
        }
        long Em(double v) => (long)Math.Round(v * Tuning.EmberGain);
        switch (s.Key)
        {
            case "ChampionChance": return Places(false);
            case "UniqueChance": return Places(true);
            case "RareDrops":
            {
                var (m, r) = RareItems.NormalChances();
                return Localize.F("普通击杀：魔法 {0}，稀有 {1}。", Elites.Pct(m), Elites.Pct(r));
            }
            case "ChestRareDrops":
            {
                var (m, r, r4) = RareItems.ChestChances();
                return Localize.F("宝箱装备：魔法 {0}，稀有 {1}，4 词缀稀有 {2}。", Elites.Pct(m), Elites.Pct(r), Elites.Pct(r4));
            }
            case "UniqueItemChance": return Localize.F("每次独特击杀 {0}。", Elites.Pct(Math.Min(1, Uniques.Chance * Tuning.UniqueItemChance)));
            case "EmberGain": return Tuning.EmberGain <= 0 ? Localize.T("No Ember.") : Localize.F("冠军 {0} 至 {1}，独特 {2} 至 {3} 余烬。", Em(3), Em(11), Em(16), Em(48));
            case "EliteGap": return Tuning.EliteGap > 0 ? Localize.F("精英出现后，怪物接下来 {0} 次为普通。", Tuning.EliteGap) : Localize.T("Elites of one monster can come in a row.");
            default: return "";
        }
    }

    readonly List<(Tuning.Setting Setting, Label Value, Label Effect)> _settingLabels = new();
    Button? _resetSettings;

    void SettingsPage()
    {
        _settingLabels.Clear();
        var top = Section();
        var tv = new VBoxContainer();
        tv.AddThemeConstantOverride("separation", 4);
        tv.AddChild(Text(Localize.T("Settings"), Style.Accent, 17));
        tv.AddChild(Text(Localize.T("How often Champions and Uniques come, how often rare items drop and how much Ember you get. Each number multiplies the "
                         + "mod's own: x1 is how One Style comes, x2 twice as often, x0 never. They count for all your characters."), Style.Muted, 12));
        if (Tuning.Problem != "") tv.AddChild(Text(Tuning.Problem, Style.Bad, 13));
        top.AddChild(tv);
        _body.AddChild(top);

        var box = Section();
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        foreach (Tuning.Setting s in Tuning.All)
        {
            var one = new VBoxContainer();
            one.AddThemeConstantOverride("separation", 2);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 12);
            Label name = Style.Label(Localize.T(s.Name), Style.Text, 14);
            name.CustomMinimumSize = new Vector2(250, 0);
            name.TooltipText = Localize.T(s.Help);
            name.MouseFilter = Control.MouseFilterEnum.Pass;
            row.AddChild(name);
            var slider = new HSlider { MinValue = 0, MaxValue = s.Max, Step = s.Step, Value = Tuning.Get(s.Key), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, FocusMode = Control.FocusModeEnum.None, TooltipText = Localize.T(s.Help), Name = "Setting" + s.Key };
            row.AddChild(slider);
            Label value = Style.Label(Tuning.Show(s, Tuning.Get(s.Key)), Tuning.Get(s.Key) == s.Default ? Style.Text : Style.Good, 14);
            value.CustomMinimumSize = new Vector2(60, 0);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            row.AddChild(value);
            one.AddChild(row);
            Label effect = Text(Effect(s), Style.Muted, 12);
            one.AddChild(effect);
            v.AddChild(one);
            _settingLabels.Add((s, value, effect));
            Tuning.Setting setting = s;
            slider.ValueChanged += x =>
            {
                Tuning.Set(setting.Key, x);
                // the labels follow the slider in place: a repaint would take the slider away from under the mouse
                foreach (var (ls, lv, le) in _settingLabels)
                {
                    lv.Text = Tuning.Show(ls, Tuning.Get(ls.Key));
                    lv.AddThemeColorOverride("font_color", Tuning.Get(ls.Key) == ls.Default ? Style.Text : Style.Good);
                    le.Text = Effect(ls);
                }
                if (_resetSettings != null && GodotObject.IsInstanceValid(_resetSettings)) _resetSettings.Disabled = Tuning.AllDefault;
                _signature = Signature();
            };
        }
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 10);
        var reset = new Button { Text = Localize.T("Back to x1 (as the mod comes)"), FocusMode = Control.FocusModeEnum.None, Disabled = Tuning.AllDefault };
        _resetSettings = reset;
        reset.Pressed += () => { Tuning.ResetAll(); Repaint(); };
        buttons.AddChild(reset);
        v.AddChild(buttons);
        box.AddChild(v);
        _body.AddChild(box);

        _body.AddChild(Text(Localize.T("The chances are before the rising chance after many kills, the trophies and the powers of your items, which add to them as "
                            + "always. A tier set to x0 never comes, not even after many kills. Elites come only while you play, never while the game is closed."), Style.Muted, 12));
        _body.AddChild(Text(Localize.F("保存在 {0}。你也可以用文本编辑器修改该文件，游戏运行时也可以：保存后几秒钟 One Style 会重新读取。余烬、战利品和掉落过滤器按角色保存。", Tuning.FilePath), Style.Muted, 12));
    }

    // ================================================================ the Elites page

    void ElitesPage()
    {
        EliteProgress p = Elites.Progress;
        var top = Section();
        var tv = new VBoxContainer();
        tv.AddThemeConstantOverride("separation", 6);
        tv.AddChild(Text(Localize.T("Champion and Unique monsters"), Style.Accent, 17));
        var (areaC, areaU) = Elites.BaseChances(Elites.Where.Area);
        tv.AddChild(Text(Localize.F("任何怪物都可能以冠军（蓝色，战斗区域 {0}）或罕见地以独特（橙色，{1}，拥有自己的名字和故事）出现："
                         + "生命值和伤害更高，拥有一个或两个词缀，战利品也好得多。仅在你游玩时出现，游戏关闭时不会。适用于所有职业，也适用于关闭。", Elites.Pct(areaC), Elites.Pct(areaU)), Style.Muted, 12));
        var toggles = new HBoxContainer();
        toggles.AddThemeConstantOverride("separation", 16);
        var on = new CheckBox { Text = Localize.T("Elites on"), ButtonPressed = Elites.Enabled, FocusMode = Control.FocusModeEnum.None };
        on.Toggled += v => { Elites.Enabled = v; Repaint(); };
        var safe = new CheckBox { Text = Localize.T("No death penalty while an elite lives"), ButtonPressed = Elites.NoDeathPenalty, FocusMode = Control.FocusModeEnum.None };
        safe.Toggled += v => { Elites.NoDeathPenalty = v; Repaint(); };
        toggles.AddChild(on);
        toggles.AddChild(safe);
        tv.AddChild(toggles);
        tv.AddChild(Text(Localize.F("余烬：{0:N0}   ·   战利品：{1} / {2}", p.Ember, p.Trophies, Elites.Known), Style.Good, 15));
        tv.AddChild(Text(Localize.T("Ember enchants gear (normal to Magic, Magic to Rare, a fourth affix) and rerolls a rare item's numbers: select it in "
                         + "your bank and use the buttons under it."), Style.Muted, 12));
        top.AddChild(tv);
        _body.AddChild(top);

        var rules = Section();
        var rv = new VBoxContainer();
        rv.AddThemeConstantOverride("separation", 3);
        rv.AddChild(Text(Localize.T("How it works"), Style.Text, 15));
        string CU(Elites.Where w) { var (c, u) = Elites.BaseChances(w); return $"{Elites.Pct(c)} / {Elites.Pct(u)}"; }
        rv.AddChild(Bullet(Localize.F("几率（冠军 / 独特）：战斗区域 {0}，你的屠杀者任务 {1}，地下城波次 {2}，地下城最终首领 {3}",
                           CU(Elites.Where.Area), CU(Elites.Where.Slayer), CU(Elites.Where.Dungeon), CU(Elites.Where.Boss))
                           + (Tuning.AllDefault ? "。" : "（按你的设置）。")
                           + (Tuning.UniqueChance > 0
                               ? "连续 100 次未出独特后几率递增，200 次时必定出现（首次独特前分别为 60 和 120 次）。"
                               : "设置中已关闭独特。")
                           + (Tuning.EliteGap > 0 ? $"出现精英后，怪物接下来 {Tuning.EliteGap} 次为普通。" : "同一只怪物的精英可能连续出现。")));
        rv.AddChild(Bullet(Localize.T("Champion: 1.35 to 3 times the hit points, +8 to 12% damage, 5% faster, one random affix (two from 1200 hit points). "
                           + "Unique: 1.7 to 6 times the hit points, +14 to 22% damage, 8% faster, its own two affixes, its own attack and sometimes a passive.")));
        rv.AddChild(Bullet(Localize.T("Affixes: Hasted (faster), Colossal (a quarter more hit points on top, +10% damage, slower), Warded (2 to 6 hits of ward), Armoured (-18% damage taken), "
                           + "Vampiric (heals from its hits, fades after 25 s), Enraging (stronger below 40% hit points).")));
        rv.AddChild(Bullet(Localize.T("Safety: an elite's hit is never more than 1.3 times the monster's own, and after 60 s it tires (+5% damage taken every 5 s).")));
        long Em(double v) => (long)Math.Round(v * Tuning.EmberGain);
        rv.AddChild(Bullet(Localize.F("奖励：冠军 2 次、独特 5 次额外掷取怪物自身战利品（含金币），战斗经验 +25% / +50%，以及余烬"
                           + "（冠军 {0} 至 {1}，独特 {2} 至 {3}）。首次击杀某只怪物的冠军或独特会获得更多。", Em(3), Em(11), Em(16), Em(48))));
        rv.AddChild(Bullet(Localize.T("Trophies: your first Unique of a monster gives its trophy. Each trophy: +0.15% elite chance and +0.1% Ember.")));
        foreach (string m in Elites.Milestones()) rv.AddChild(Text("     " + Localize.T(m), m.EndsWith("(reached)") ? Style.Good : Style.Muted, 12));
        if (p.Trophies >= 100)
        {
            var mark = new Button { Text = Localize.T("Mark the monster I am fighting (+25% Unique chance)"), FocusMode = Control.FocusModeEnum.None };
            mark.Pressed += () => { Elites.MarkCurrent(); Repaint(); };
            rv.AddChild(mark);
            if (p.Marked != "") rv.AddChild(Text(Localize.T("Marked: ") + p.Marked.Replace("MelvorBase:", ""), Style.Good, 12));
        }
        rules.AddChild(rv);
        _body.AddChild(rules);

        var recent = Section();
        var cv = new VBoxContainer();
        cv.AddThemeConstantOverride("separation", 3);
        cv.AddChild(Text(Localize.T("Last elites"), Style.Text, 15));
        if (p.Recent.Count == 0) cv.AddChild(Text(Localize.T("None yet."), Style.Muted, 12));
        foreach (string line in p.Recent) cv.AddChild(Text(line, Style.Text, 12));
        recent.AddChild(cv);
        _body.AddChild(recent);
        _body.AddChild(RareSection());
        if (UniquePowers.StatusLines() is { Count: > 0 } powers)
        {
            var box = Section();
            var pv = new VBoxContainer();
            pv.AddThemeConstantOverride("separation", 3);
            pv.AddChild(Text(Localize.T("Your unique items"), Style.Text, 15));
            foreach (string line in powers) pv.AddChild(Text(line, RareItems.Colors[Rarity.Unique], 12));
            pv.AddChild(Text(Localize.T("Powers work while you play; the numbers here are their counters. Offline a Unique keeps its plain stats, "
                             + "and a power's price (such as Twin Volley's -40% damage) is not taken."), Style.Muted, 11));
            box.AddChild(pv);
            _body.AddChild(box);
        }
        _body.AddChild(Text(Localize.T("Your Ember, trophies and counts are kept in elites-progress.json next to the mod. Your rare items are kept in your save, "
            + "and with every save a second copy goes to \"onestyle-items\" next to the game's saves: if a game update stops the mod and the game "
            + "saves without your rare items, they come back from there when One Style works again."), Style.Muted, 12));
    }

    string _rareNote = "";

    /// <summary>Rare items: the last drops, and "make all normal" for players who remove the mod loader too.</summary>
    PanelContainer RareSection()
    {
        var box = Section();
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 4);
        // anything that went wrong with this character's rare items is said here, in red, before everything else
        foreach (string problem in RareItems.Problems.Where(p => p != RareItems.SafeNote)) v.AddChild(Text(problem, Style.Bad, 13));
        if (RareItems.Recovered > 0)
            v.AddChild(Text(Localize.F("此存档丢失了稀有物品（游戏在未加载模组时保存过）。{0} 件稀有物品已从打开此角色时保留的副本中恢复；放不回原位的在仓库里。", RareItems.Recovered), Style.Good, 13));
        if (RareItems.Data.NormalPending.Count > 0)
            v.AddChild(Text(Localize.F("{0} 件普通物品正等待仓库空位（请腾出栏位；暂勿移除模组）。", RareItems.Data.NormalPending.Values.Sum()), Style.Bad, 13));
        v.AddChild(Text(Localize.T("How rare drops work"), Style.Text, 15));
        v.AddChild(Bullet(Localize.T("Magic (blue) has 2 affixes, Rare (yellow) 3, one in five 4, Unique (orange) is a fixed item of one monster's Unique. "
                          + "They go straight into your bank with a coloured frame.")));
        var (nm, nr) = RareItems.NormalChances();
        v.AddChild(Bullet(Localize.F("普通击杀：魔法 {0}，稀有 {1}。冠军必定掉落 1 件（魔法 60%，稀有 33%，4 词缀稀有 7%）。"
                          + "独特掉落 2 件（1 件稀有，1 件按冠军几率），并有 {2} 几率掉落其专属独特物品。"
                          + "战斗区域中 {3} 的击杀为冠军，因此大多数稀有物品来自冠军。", Elites.Pct(nm), Elites.Pct(nr), Elites.Pct(System.Math.Min(1, Uniques.Chance * Tuning.UniqueItemChance)), Elites.Pct(Elites.BaseChances(Elites.Where.Area).Champion))));
        v.AddChild(Bullet(Localize.T("The item level is the monster's combat level (+5 on your Slayer task or from a dungeon's last boss, which also gives "
                          + "one more item). It sets the best affix tier: T5 below 15, T4 from 15, T3 from 35, T2 from 60, T1 from 85. "
                          + "Each affix is that best tier 60% of the time and one tier lower 40%. You need about 80% of the item level to wear it.")));
        v.AddChild(Bullet(Localize.T("The gear is any piece near the monster's level, not only its own drops (a Golbin can drop a rare Stone Sword, never "
                          + "a level 50 item); every slot is as likely, weapons only of your class's style. A monster's drop list shows them all "
                          + "(\"Show possible items\"); the percentage there is the share of its rare drops, not a chance per kill.")));
        var (chM, chR, chR4) = RareItems.ChestChances();
        v.AddChild(Bullet(Localize.F("地下城装备（鲜血与溺水套装、星疫、黑龙靴……）只能从对应地下城获得稀有版本："
                          + "箱子产出的装备可为稀有（魔法 {0}，稀有 {1}，4 词缀稀有 {2}），最终首领的稀有掉落同样可能是该地下城装备。冠军最终首领使地下城奖励变为 3 倍，独特为 6 倍。", Elites.Pct(chM), Elites.Pct(chR), Elites.Pct(chR4))));
        v.AddChild(Bullet(Localize.T("A rare javelin, boomerang or throwing hammer is never used up: it needs no ammo and stays in your hand.")));
        v.AddChild(Bullet(Localize.T("Hold Alt over a rare item to see each affix's tier and range. In the bank, Ember enchants gear and rerolls a Magic or Rare item's numbers. "
                          + "Too many? Choose below which new drops reach your bank: the others are sold at once for their price, even when "
                          + "the bank is full. Unique items, dungeon chests and Bulk Sell's own \"Auto-sell\" rules are not touched by it.")));
        // one line: the label and the choice at their own widths (a wrapping label in a row shrinks to a letter a line)
        var keepRow = new HBoxContainer();
        keepRow.AddThemeConstantOverride("separation", 10);
        keepRow.AddChild(Style.Label(Localize.T("New drops:"), Style.Text, 13));
        var keep = new OptionButton { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(280, 0),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            TooltipText = Localize.T("Which new rare drops from monsters go into your bank. The others are sold at once (gold, also with a full bank).") };
        foreach (string name in RareItems.KeepDropsNames) keep.AddItem(name);
        keep.Selected = RareItems.KeepDrops;
        keep.ItemSelected += i => { RareItems.KeepDrops = (int)i; Repaint(); };
        keepRow.AddChild(keep);
        v.AddChild(keepRow);
        if (RareItems.FilteredCount > 0)
            v.AddChild(Text(Localize.F("自打开此角色以来，过滤器已出售 {0:N0} 个掉落，获得 {1:N0} 金币。", RareItems.FilteredCount, RareItems.FilteredGold), Style.Good, 12));
        foreach (RolledItem r in RareItems.LastDrops.GetRange(0, System.Math.Min(8, RareItems.LastDrops.Count)))
        {
            Label l = Text(Localize.F("{0}：{1}", RareItems.RarityDisplay(r.Rarity), r.Name), RareItems.Colors[r.Rarity], 12);
            v.AddChild(l);
        }
        if (RareItems.Data.Pending.Count > 0)
            v.AddChild(Text(Localize.F("{0} 件物品正等待仓库空位。", RareItems.Data.Pending.Count), Style.Bad, 12));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var normal = new Button { Text = Localize.T("Make all rare items normal"), FocusMode = Control.FocusModeEnum.None,
            TooltipText = Localize.T("Only needed before you remove the mod loader itself. When you remove just One Style, the mod loader puts their normal items "
                          + "(and the rings of Ring Slot 3 to 6) in your bank on its own.") };
        normal.Pressed += () =>
        {
            if (MelvorModLoader.GameAccess.CurrentGame is not { IsSaveLoaded: true } game) return;
            var (made, waiting) = RareItems.MakeAllNormal(game);
            _rareNote = RareItems.SafeMode ? Localize.T("Rare items rest for this character (see the note above): nothing was changed.")
                : Localize.F("{0} 件物品已变为普通物品。", made) + (waiting > 0 ? Localize.F("其中 {0} 件等待仓库空位：请腾出栏位，它们会自动放入。放完前请勿移除模组。", waiting) : "");
            Repaint();
        };
        row.AddChild(normal);
        // one press sells every Magic item you have not locked (denge-2 11)
        var sell = new Button { Text = Localize.T("Sell unlocked Magic items"), FocusMode = Control.FocusModeEnum.None,
            TooltipText = Localize.T("Sells every Magic (blue, 2 affixes) item in your bank at its price, except those you locked in the bank. "
                          + "Rare and Unique items are never sold by this button.") };
        sell.Pressed += () =>
        {
            if (MelvorModLoader.GameAccess.CurrentGame is not { IsSaveLoaded: true } game) return;
            var (items, gold) = RareItems.SellMagic(game);
            _rareNote = items == 0 ? Localize.T("No unlocked Magic items in the bank.") : Localize.F("已出售 {0} 件魔法物品，获得约 {1:N0} 金币。", items, gold);
            Repaint();
        };
        row.AddChild(sell);
        if (_rareNote != "") row.AddChild(Text(_rareNote, Style.Good, 12));
        v.AddChild(row);
        box.AddChild(v);
        return box;
    }

    string _ringNote = "";

    /// <summary>The six ring slots (every class, and Off too) and the button to empty slots 2 to 6 before removing the mod.</summary>
    PanelContainer RingSection()
    {
        var box = Section();
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 4);
        v.AddChild(Text(Localize.F("{0} 个戒指栏位", Rings.Total), Style.Text, 15));
        v.AddChild(Text(Localize.T("Ring Slot 2 is open without its Crafting 150 lock, and four more ring slots are on the equipment grid. "
                        + "Each game ring counts once: wear different rings. Rare copies of one ring all add their affixes, "
                        + "but that ring's own bonuses count once. Works with every class, and with Off."), Style.Muted, 12));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var bank = new Button { Text = Localize.T("Put rings 2-6 in the bank") };
        bank.Pressed += () =>
        {
            if (MelvorModLoader.GameAccess.CurrentGame is not { IsSaveLoaded: true } game) return;
            var (moved, worn, waiting) = Rings.ToBankCounted(game);
            _ringNote = Localize.F("已将 {0} 枚戒指放入仓库。", moved)
                + (worn > 0 ? Localize.F("还有 {0} 枚仍佩戴：请腾出仓库空间后重试。", worn) : "")
                + (waiting > 0 ? Localize.F("其他配装中有 {0} 枚等待空位，会自动放入。", waiting) : "");
            Repaint();
        };
        row.AddChild(bank);
        if (_ringNote != "") row.AddChild(Text(_ringNote, Style.Good, 12));
        v.AddChild(row);
        v.AddChild(Text(Localize.T("Removing One Style: the mod loader puts the rings of Ring Slot 3 to 6 in your bank by itself (Ring Slot 2 is the game's own "
                        + "and keeps its ring). Removing the mod loader too: press this first."), Style.Muted, 12));
        if (Rings.Problems.Count > 0) v.AddChild(Text(Localize.T("Ring slots: ") + string.Join("; ", Rings.Problems), Style.Bad, 12));
        box.AddChild(v);
        return box;
    }

    static PanelContainer Section()
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", Style.Box(Style.Card, 6, Style.Line, 1, 14, 10));
        return p;
    }

    static Label Text(string text, Color color, int size)
    {
        Label l = Style.Label(text, color, size);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    static Label Bullet(string text) => Text("•  " + text, Style.Text, 13);
}
