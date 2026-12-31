using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CheatMenu;
using GamesByMalcs.Melvor2.Components.CombatAreas;
using GamesByMalcs.Melvor2.Components.CombatLoot;
using GamesByMalcs.Melvor2.Components.CombatPassives;
using GamesByMalcs.Melvor2.Entities.Combat;
using Godot;

namespace OneStyle;

/// <summary>
/// The "Elites" button on every monster of the combat area menu, and the window it opens: the monster as Normal,
/// Champion and Unique side by side (picture, numbers, affixes, signature attack, story), with what each one gives.
/// </summary>
public static partial class Elites
{
    const string EliteButtonName = "OneStyleElitesButton";

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_ViewStatsButton")]
    static extern Button ViewStatsButtonOf(EnemyOptionsPanel panel);
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Enemy")]
    static extern Enemy? EnemyOf(EnemyOptionsPanel panel);

    /// <summary>More lines per tier for the window, from the item systems (rare items, the Unique's own item).</summary>
    public static Func<Enemy, EliteTier, IEnumerable<(string Text, Color Color, Texture2D? Icon)>>? DropLines;

    static CanvasLayer? s_infoLayer;

    static void AddEliteButton(EnemyOptionsPanel panel)
    {
        try
        {
            if (!GodotObject.IsInstanceValid(panel)) return;
            Button stats = ViewStatsButtonOf(panel);
            if (stats?.GetParent() is not Node parent || parent.GetNodeOrNull(EliteButtonName) != null) return;
            var button = new Button { Name = EliteButtonName, Text = Localize.T("Elites"), TooltipText = Localize.T("This monster as a Champion and as a Unique, and what they drop."),
                FocusMode = Control.FocusModeEnum.None };
            button.AddThemeColorOverride("font_color", UniqueColor);
            button.Pressed += () =>
            {
                if (EnemyOf(panel) is { } enemy) OpenInfo(enemy);
            };
            parent.AddChild(button);
            parent.MoveChild(button, stats.GetIndex() + 1);
        }
        catch (Exception e) { Log("One Style: the Elites button could not be added: " + e.Message); }
    }

    public static bool InfoOpen => s_infoLayer != null && GodotObject.IsInstanceValid(s_infoLayer) && s_infoLayer.Visible;
    public static string InfoText = "";

    /// <summary>Opens the window for one monster.</summary>
    public static void OpenInfo(Enemy enemy)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        CloseInfo();
        EliteInfo? info = InfoOf(enemy.Id);
        s_infoLayer = new CanvasLayer { Layer = 117, Name = "OneStyleEliteInfo" };
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = Control.MouseFilterEnum.Stop };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        shade.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) CloseInfo(); };
        s_infoLayer.AddChild(shade);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        s_infoLayer.AddChild(center);
        var panel = new PanelContainer { Theme = Localize.ThemeFor(Style.Build()), CustomMinimumSize = new Vector2(1040, 0) };
        StyleBoxFlat frame = Style.PanelFrame();
        frame.BorderColor = UniqueColor.Darkened(0.4f);
        frame.SetContentMarginAll(16);
        panel.AddThemeStyleboxOverride("panel", frame);
        center.AddChild(panel);
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 10);
        panel.AddChild(root);

        var header = new HBoxContainer();
        header.AddChild(Style.Label(Localize.F("{0}  ·  精英版本", enemy.DisplayName.Text), UniqueColor, 19));
        header.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        var close = new Button { Text = Localize.T("Close"), FocusMode = Control.FocusModeEnum.None };
        close.Pressed += CloseInfo;
        header.AddChild(close);
        root.AddChild(header);

        if (info == null)
        {
            root.AddChild(Style.Label(Localize.T("This monster has no Champion or Unique version (it has no picture in the game yet)."), Style.Muted, 14));
        }
        else
        {
            double hp = enemy.BaseMaxHitpoints;
            double interval = enemy.Stats.Stats.FirstOrDefault(s => s.Stat.Id == "MelvorBase:AttackInterval")?.Value ?? 2400;
            var columns = new HBoxContainer();
            columns.AddThemeConstantOverride("separation", 12);
            columns.AddChild(Column(enemy, info, EliteTier.Normal, hp, interval));
            columns.AddChild(Column(enemy, info, EliteTier.Champion, hp, interval));
            columns.AddChild(Column(enemy, info, EliteTier.Unique, hp, interval));
            var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                CustomMinimumSize = new Vector2(0, Math.Clamp(tree.Root.GetVisibleRect().Size.Y - 200, 300, 760)) };
            columns.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            scroll.AddChild(columns);
            root.AddChild(scroll);
            int[] kills = s_progress.KillsOf(enemy.Id);
            int since = s_progress.SinceUnique.GetValueOrDefault(enemy.Id);
            root.AddChild(Style.Label(Localize.F("你的击杀：普通 {0}，冠军 {1}，独特 {2}  ·  距上次独特：{3}", kills[0], kills[1], kills[2], since)
                                      + (kills[2] > 0 ? "  ·  已拥有战利品" : "  ·  尚无战利品"), Style.Muted, 13));
        }
        tree.Root.AddChild(s_infoLayer);
        InfoText = string.Join(" | ", Find<Label>(s_infoLayer).Select(l => l.Text));
    }

    public static void CloseInfo()
    {
        if (s_infoLayer != null && GodotObject.IsInstanceValid(s_infoLayer)) s_infoLayer.QueueFree();
        s_infoLayer = null;
    }

    static Control Column(Enemy enemy, EliteInfo info, EliteTier tier, double hp, double interval)
    {
        Color color = tier switch { EliteTier.Champion => ChampionColor, EliteTier.Unique => UniqueColor, _ => Style.Text };
        var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        StyleBoxFlat box = Style.Box(Style.Card, 6, tier == EliteTier.Normal ? Style.Line : color, tier == EliteTier.Normal ? 1 : 2, 12, 10);
        card.AddThemeStyleboxOverride("panel", box);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 4);
        card.AddChild(v);

        Texture2D? picture = tier == EliteTier.Normal ? enemy.Sprite : TextureOf(info, tier);
        v.AddChild(new TextureRect { Texture = picture, CustomMinimumSize = new Vector2(0, 170), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
        string title = tier switch { EliteTier.Champion => Localize.T("Champion") + " " + enemy.DisplayName.Text, EliteTier.Unique => info.UniqueName, _ => enemy.DisplayName.Text };
        Label name = Style.Label(title, color, 16);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        v.AddChild(name);
        void Line(string text, Color c, int size = 12)
        {
            Label l = Style.Label(text, c, size);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            v.AddChild(l);
        }
        if (tier == EliteTier.Unique) Line(info.Story, Style.Muted);

        if (tier == EliteTier.Normal)
        {
            Line(Localize.F("生命值 {0:N0}  ·  每 {1:0.00} 秒攻击一次", hp, interval / 1000), Style.Text);
            Line(Localize.T("Your normal fight."), Style.Muted);
            AddDrops(v, enemy, tier);
            return card;
        }
        bool unique = tier == EliteTier.Unique;
        List<string> affixes = unique ? info.Affixes.ToList() : new List<string>();
        EliteNumbers n = Compute(hp, interval, unique, affixes, unique ? info : null);
        Line(Localize.F("生命值 {0:N0}（x{1:0.##}）  ·  每 {2:0.00} 秒攻击一次", hp * n.HpMult, n.HpMult, interval * (1 + n.Speed) / 1000), Style.Text);
        Line(Localize.F("伤害 +{0:0}%  ·  精准 +{1:0}%  ·  防护 +{2:0}%", n.Damage * 100, n.Accuracy * 100, n.Protection * 100), Style.Text);
        if (unique)
        {
            foreach (string a in affixes)
                if (AffixInfo.TryGetValue(a, out var ai)) Line("• " + Localize.T(ai.Text), ai.Color);
            if (n.Signature && s_game != null && s_game.Data.TryGetObject(info.Signature, out Attack? sig))
                Line(Localize.T("• Signature attack: ") + sig.DisplayName.Text, new Color(0.95f, 0.75f, 0.45f));
            if (info.Passive != "" && s_game != null && s_game.Data.TryGetObject(info.Passive, out CombatPassive? passive) && !enemy.Passives.Contains(passive))
                Line(Localize.T("• Passive: ") + passive.DisplayName.Text, new Color(0.95f, 0.75f, 0.45f));
        }
        else
        {
            Line(hp >= 1200 ? Localize.T("Two random affixes from:") : Localize.T("One random affix from:"), Style.Muted);
            foreach (var (a, ai) in AffixInfo) Line("• " + ai.Text, ai.Color);
        }
        int band = Band(hp);
        bool hasLoot = enemy.Drops.FixedItems.Count > 0 || enemy.Drops.ItemTables.Count > 0 || enemy.Drops.FixedCurrencies.Count > 0;
        // Ember as EliteRewards gives it: the settings' EmberGain, half again for a monster without loot
        double em = Tuning.EmberGain * (hasLoot ? 1 : 1.5);
        long E(double v) => (long)Math.Round(v * em);
        Line(unique
            ? Localize.F("奖励：{0}，战斗经验 +50%，余烬 {1}（首次击杀 +3 次掷取，+{2} 余烬，其战利品）", hasLoot ? Localize.T("5 more loot rolls") : Localize.T("gold from its hit points"), E(12 + 4 * band), E(40))
            : Localize.F("奖励：{0}，战斗经验 +25%，余烬 {1}（首次击杀 +1 次掷取，+{2} 余烬）", hasLoot ? Localize.T("2 more loot rolls") : Localize.T("gold from its hit points"), E(2 + band), E(10)), Style.Good);
        Line(unique ? Localize.F("几率：{0}{1}。", Elites.ChancesText(unique: true), Tuning.UniqueChance > 0 ? "，连续 100 次未出后递增" : "")
                    : Localize.F("几率：{0}。", Elites.ChancesText(unique: false)), Style.Muted);
        AddDrops(v, enemy, tier);
        return card;
    }

    static void AddDrops(VBoxContainer v, Enemy enemy, EliteTier tier)
    {
        if (DropLines == null) return;
        foreach (var (text, color, icon) in DropLines(enemy, tier))
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            if (icon != null)
                row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(24, 24), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            Label l = Style.Label(text, color, 12);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(l);
            v.AddChild(row);
        }
    }
}
