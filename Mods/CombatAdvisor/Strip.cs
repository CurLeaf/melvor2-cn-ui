using System;
using System.Globalization;
using Adventurers;
using GamesByMalcs.Melvor2.Components.CombatAreas;
using GamesByMalcs.Melvor2.Entities.Combat;
using Godot;
using System.Collections.Generic;
using System.Linq;
using GamesByMalcs.Melvor2.Components.CombatEffects;
using GamesByMalcs.Melvor2.Components.Characters;

namespace CombatAdvisor;

/// <summary>Colours, words and number formats the strip and the window share.</summary>
public static class Words
{
    public static readonly Color SafeColour = new(0.30f, 0.78f, 0.35f);
    public static readonly Color RiskyColour = new(1.00f, 0.66f, 0.18f);
    public static readonly Color DeadlyColour = new(0.93f, 0.25f, 0.22f);
    public static readonly Color UnknownColour = new(0.62f, 0.60f, 0.57f);

    public static Color Of(Verdict v) => v switch
    {
        Verdict.Safe => SafeColour, Verdict.Risky => RiskyColour, Verdict.Deadly => DeadlyColour, _ => UnknownColour,
    };

    public static string Name(Verdict v) => v switch
    {
        Verdict.Safe => Lang.T("SAFE"), Verdict.Risky => Lang.T("RISKY"), Verdict.Deadly => Lang.T("DEADLY"), _ => Lang.T("UNKNOWN"),
    };

    /// <summary>"1 in 4 attacks", "every attack", "15% of attacks".</summary>
    public static string HowOften(double chance)
    {
        if (chance >= 0.999) return Lang.T("every attack");
        double n = 1 / chance;
        if (Math.Abs(n - Math.Round(n)) < 0.02 && n <= 20) return Lang.F("1 in {0} attacks", Math.Round(n).ToString("0", CultureInfo.InvariantCulture));
        return Lang.F("{0}% of attacks", (chance * 100).ToString("0", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// A special attack in plain words: "Crushing Blade, 1 in 4 attacks: 3 hits of 85% damage; can stun (10% a hit)".
    /// </summary>
    public static string Special(Attack attack, double chance)
    {
        var c = CultureInfo.InvariantCulture;
        var hits = new List<string>();
        foreach (AttackHit hit in attack.Hits)
        {
            var parts = hit.Damage.Select(d => d.Formula switch
            {
                NormalDamageFormula n => Lang.F("{0}% damage", (n.Percent * 100).ToString("0.#", c)),
                MaxHitDamageFormula m => Lang.F("{0}% of your max hit", (m.Percent * 100).ToString("0.#", c)),
                _ => Lang.T("damage"),
            }).ToList();
            string what = parts.Count == 0 ? Lang.T("no damage") : string.Join(" + ", parts);
            if (what == Lang.F("{0}% damage", "0")) what = Lang.T("no damage");
            hits.Add(hit.Count == 1 ? Lang.F("1 hit of {0}", what) : Lang.F("{0} hits of {1}", hit.Count.ToString("0", c), what));
        }
        // merge "1 hit of X" groups that only differ by their timing
        string how = string.Join(Lang.T(", then "), hits);
        var effects = attack.PreHitEffects.Concat(attack.OnHitEffects)
            .Select(e => $"{(e.AppliesTo == RelativeCharacter.Self ? Lang.T("gives you") : Lang.T("can cause"))} {e.Effect.Data.DisplayName.Text}"
                         + (e.Chance < 0.999 ? $" ({(e.Chance * 100).ToString("0.#", c)}%{(attack.Hits.Sum(h => h.Count) > 1 ? Lang.T(" a hit") : "")})" : ""))
            .Distinct().ToList();
        string text = Lang.F("{0}, {1}: {2}", attack.DisplayName.Text, HowOften(chance), how);
        if (!attack.IsAvoidable) text += Lang.T(" (cannot miss)");
        if (effects.Count > 0) text += "; " + string.Join(", ", effects);
        return text;
    }

    /// <summary>12, 1.2k, 24.5k, 1.3M.</summary>
    public static string Short(double n)
    {
        var c = CultureInfo.InvariantCulture;
        if (n >= 1_000_000) return (n / 1_000_000).ToString(n >= 10_000_000 ? "0" : "0.0", c) + "M";
        if (n >= 1_000) return (n / 1_000).ToString(n >= 10_000 ? "0" : "0.0", c) + "k";
        if (n >= 10) return Math.Round(n).ToString("0", c);
        if (n >= 0.05) return n.ToString("0.0", c);
        return n > 0 ? "<0.1" : "0";
    }

    public static string Hours(double h)
    {
        if (double.IsInfinity(h) || h > 999) return Lang.T("for ever");
        if (h >= 10) return Lang.F("{0} h", Math.Floor(h).ToString(CultureInfo.InvariantCulture));
        int minutes = (int)Math.Round(h * 60);
        return minutes >= 60 ? Lang.F("{0} h {1} min", minutes / 60, minutes % 60) : Lang.F("{0} min", minutes);
    }

    /// <summary>A small coloured box with the verdict word (the strip and the window).</summary>
    public static PanelContainer Pill(Verdict v, int size = 12)
    {
        var pill = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        Color c = Of(v);
        StyleBoxFlat box = Look.Flat(new Color(c.R * 0.22f, c.G * 0.22f, c.B * 0.22f), c, size > 12 ? 12 : 8, size > 12 ? 4 : 2, 4);
        box.SetBorderWidthAll(1);
        pill.AddThemeStyleboxOverride("panel", box);
        Label word = Look.Body(Name(v), size);
        word.Modulate = c;
        pill.AddChild(word);
        return pill;
    }
}

/// <summary>
/// The line the advisor adds to a monster card in the game's combat area menu: verdict, kills, XP and food per
/// hour, and the button to the advisor window. The game reuses its cards; the strip follows the monster bound.
/// </summary>
public sealed class Strip
{
    public const string NodeName = "CombatAdvisorStrip";

    public PanelContainer Root { get; }
    readonly HBoxContainer _row;
    readonly Button _open;
    public string Key { get; private set; } = "";
    public CombatArea? Area { get; private set; }
    public Enemy? Enemy { get; private set; }
    public bool Filled { get; private set; }

    public event Action<CombatArea, Enemy>? Opened;

    public Strip()
    {
        Root = new PanelContainer { Name = NodeName, MouseFilter = Control.MouseFilterEnum.Pass, CustomMinimumSize = new Vector2(0, 30) };
        StyleBoxFlat box = Look.Flat(new Color(0.09f, 0.08f, 0.07f, 0.92f), new Color(0.30f, 0.27f, 0.24f), 10, 3, 4);
        box.SetBorderWidthAll(1);
        Root.AddThemeStyleboxOverride("panel", box);
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 14);
        _row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _row.AddThemeConstantOverride("separation", 14);
        line.AddChild(_row);
        _open = Look.Push(Lang.T("Advisor"));
        _open.TooltipText = Lang.T("Combat Advisor: the fight worked out with your own gear, stance, food and bonuses.");
        _open.Pressed += () => { if (Area != null && Enemy != null) Opened?.Invoke(Area, Enemy); };
        line.AddChild(_open);
        Root.AddChild(line);
    }

    /// <summary>The monster the card shows now; the strip says "working it out" until <see cref="Show"/>.</summary>
    public void Bind(string key, CombatArea area, Enemy enemy)
    {
        if (key == Key) return;
        Key = key;
        Area = area;
        Enemy = enemy;
        Filled = false;
        Clear();
        _row.AddChild(Look.Caption(Lang.T("Combat Advisor: working it out...")));
    }

    /// <summary>Something went wrong for this monster: say so (never last monster's numbers).</summary>
    public void Fail(string text)
    {
        Clear();
        Filled = true;
        Label why = Look.Caption(text);
        why.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _row.AddChild(why);
        Root.TooltipText = text;
    }

    public void Show(Outlook o, Setup? setup = null)
    {
        Clear();
        Filled = true;
        _row.AddChild(Words.Pill(o.Verdict));
        string whyText = Local(o.Why), problemText = Local(o.Problem);
        if (o.Fight == null)
        {
            Label why = Look.Caption(whyText);
            why.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            why.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            why.ClipText = true;
            _row.AddChild(why);
            Root.TooltipText = whyText;
            return;
        }
        _row.AddChild(Stat(Words.Short(o.KillsPerHour), Lang.T("kills/h")));
        if (o.MainXp is { } xp) _row.AddChild(Stat(Words.Short(xp.PerHour), SkillName(Combat.Local(xp.Level.Id)) + Lang.T("XP/h")));
        if (o.FoodPerHour > 0 && o.Fight.Heal > 0)
        {
            HBoxContainer food = Stat(Words.Short(o.FoodPerHour), Lang.T("food/h"));
            _row.AddChild(food);
            // the food in the bank lasts less than an hour: say so, in amber
            double lasts = setup == null ? double.PositiveInfinity : setup.FoodOwned / o.FoodPerHour;
            if (lasts < 1)
            {
                food.Modulate = Words.RiskyColour;
                _row.AddChild(Look.Text(Lang.F("food lasts {0}", Words.Hours(lasts)), "fs12_bold_grey", 12, Words.RiskyColour));
            }
        }
        else _row.AddChild(Stat("0", Lang.T("food/h")));
        if (problemText != "") _row.AddChild(Look.Text(problemText.Split(':')[0], "fs12_bold_grey", 12, Words.RiskyColour));
        string special = "";
        if (o.Fight.MySpecials.Count > 0)
        {
            // their weapon's special attack is part of these numbers (amber: some of what it does is left out)
            string names = string.Join(", ", o.Fight.MySpecials.Select(s => s.Name));
            bool partly = o.Fight.LeftOut.Count > 0;
            _row.AddChild(Look.Text(partly ? Lang.F("{0} partly counted", names) : Lang.F("{0} counted", names), "fs12_bold_grey", 12, partly ? Words.RiskyColour : null));
            special = "\n" + string.Join("\n", o.Fight.MySpecials.Select(s => Lang.F("Your special attack {0} ({1}) is part of these numbers.", s.Name, Words.HowOften(s.Chance))));
            if (partly) special += "\n" + Lang.F("Not counted: {0}.", string.Join(", ", o.Fight.LeftOut));
        }
        Root.TooltipText = whyText + (problemText != "" && problemText != whyText ? "\n" + problemText : "") + special;
    }

    /// <summary>The skill's name as the game shows it, except the ids the game keeps in English ("Hitpoints").</summary>
    internal static string SkillName(string local) => Lang.IsChinese ? local switch
    {
        "Hitpoints" => "生命值", "Attack" => "攻击", "Strength" => "力量", "Defence" => "防御",
        "Ranged" => "远程", "Magic" => "魔法", _ => local,
    } : local;

    /// <summary>Why the fight cannot be worked out, in the player's language: the model's words were written for
    /// adventurers and in English; the advisor restates them for the player (and now and then in Chinese).</summary>
    internal static string Local(string text)
    {
        if (!Lang.IsChinese || text == "") return text;
        if (Shapes(text, "Not yet: {0}.") is { } notYet) return Lang.F("The advisor does not know {0} yet.", notYet[0].TrimEnd('.'));
        if (Shapes(text, "{0}: {1}.") is { } named) return Lang.F("{0}：{1}。", named[0], Strip.Local(named[1]));
        if (Shapes(text, "{0}: {1}") is { } named2) return Lang.F("{0}：{1}", named2[0], Strip.Local(named2[1]));
        if (Shapes(text, "Too dangerous: one hit of this monster can do {0} damage, and the adventurer only eats at {1} of {2} hitpoints. More Defence, Hitpoints or armour is needed.") is { } eat) return Lang.F("Too dangerous: one hit of this monster can do {0} damage, and the adventurer only eats at {1} of {2} hitpoints. More Defence, Hitpoints or armour is needed.", eat[0], eat[1], eat[2]);
        if (Shapes(text, "Too dangerous: {0} can knock them out. More Defence, Hitpoints or armour is needed.") is { } knock) return Lang.F("Too dangerous: {0} can knock them out. More Defence, Hitpoints or armour is needed.", knock[0]);
        if (Shapes(text, "It is too dark there for the adventurer to hit {0}: they need light (a lantern, glowing food...).") is { } dark) return Lang.F("It is too dark there to hit {0}: you need light (a lantern, glowing food...).", dark[0]);
        if (Shapes(text, "The adventurer cannot beat {0}: they cannot hurt it fast enough.") is { } beat) return Lang.F("You cannot hurt {0} fast enough to beat it.", beat[0]);
        if (Shapes(text, "The adventurer cannot hurt this monster.") != null) return Lang.T("You cannot hurt this monster.");
        if (Shapes(text, "This monster hits back: the adventurer needs food.") != null) return Lang.T("This monster hits back: the adventurer needs food.");
        if (Shapes(text, "This monster hurts them: the adventurer needs food.") != null) return Lang.T("This monster hurts them: the adventurer needs food.");
        if (Shapes(text, "The weapon cannot be used in that stance.") != null) return Lang.T("The weapon cannot be used in that stance.");
        if (Shapes(text, "Choose a spell for them to cast.") != null) return Lang.T("Choose a spell to cast.");
        if (Shapes(text, "The weapon needs ammunition.") != null) return Lang.T("The weapon needs ammunition.");
        if (Shapes(text, "The weapon cannot {0}") != null) return Lang.F("Your weapon cannot {0}", Local(Shapes(text, "The weapon cannot {0}")![0]));
        if (Shapes(text, "The weapon needs {0}") != null) return Lang.F("Your weapon needs {0}", Local(Shapes(text, "The weapon needs {0}")![0]));
        if (Shapes(text, "Needs {0} {1} (the adventurer has {2}).") is { } needs) return Lang.F("Needs {0} {1} (your level is {2}).", needs[0], needs[1], needs[2]);
        if (Shapes(text, "Needs your {0} level {1}.") is { } level) return Lang.F("Needs your {0} level {1}.", level[0], level[1]);
        if (Shapes(text, "You have not unlocked {0} yet.") is { } locked) return Lang.F("You have not unlocked {0} yet.", locked[0]);
        if (Shapes(text, "{0} is used up as it is worn; adventurers cannot use those yet.") is { } used) return Lang.F("{0} is used up as it is worn; adventurers cannot use those yet.", used[0]);
        if (Shapes(text, "{0} has a special attack; adventurers cannot use those yet.") is { } spec) return Lang.F("{0} has a special attack; adventurers cannot use those yet.", spec[0]);
        if (Shapes(text, "{0} is a special spell; adventurers cannot cast those yet.") is { } spell) return Lang.F("{0} is a special spell; adventurers cannot cast those yet.", spell[0]);
        if (Shapes(text, "{0} cannot cast {1} spells.") is { } cast) return Lang.F("{0} cannot cast {1} spells.", cast[0], cast[1]);
        if (Shapes(text, "{0} has a special attack the advisor does not know yet ({1}).") is { } mineWhy) return Lang.F("{0} has a special attack the advisor does not know yet ({1}).", mineWhy[0], mineWhy[1]);
        if (Shapes(text, "{0} is used up as it is worn; adventurers cannot use those yet.") is { } worn) return Lang.F("{0} is used up as it is worn; adventurers cannot use those yet.", worn[0]);
        if (Shapes(text, "This monster has no way of fighting the model knows.") != null) return Lang.T("This monster has no way of fighting the model knows.");
        if (Shapes(text, "{0}: too many effects at once (not yet).") is { } many) return Lang.F("{0}: too many effects at once (not yet).", many[0]);
        if (Shapes(text, "Too dangerous: about {0} runs would fail (most often at {1}). More Defence, Hitpoints or armour is needed.") is { } risk) return Lang.F("Too dangerous: about {0}% of runs would fail (most often at {1}). More Defence, Hitpoints or armour is needed.", risk[0], risk[1]);
        if (Shapes(text, "Too dangerous: about {0} runs would end with everyone knocked out (most often by {1}).") is { } wipe) return Lang.F("Too dangerous: about {0}% of runs would end with everyone knocked out (most often by {1}).", wipe[0], wipe[1]);
        if (Shapes(text, "This dungeon has a place the model does not know.") != null) return Lang.T("This dungeon has a place the model does not know.");
        if (Shapes(text, "This dungeon has no monsters.") != null) return Lang.T("This dungeon has no monsters.");
        if (Shapes(text, "Monsters here hit back: the adventurer needs food.") != null) return Lang.T("Monsters here hit back: the adventurer needs food.");
        if (Shapes(text, "Out of {0}.") is { } outOf) return Lang.F("Out of {0}.", outOf[0]);
        if (Shapes(text, "Out of ammunition.") != null) return Lang.T("Out of ammunition.");
        if (Shapes(text, "Out of food.") != null) return Lang.T("Out of food.");
        if (Shapes(text, "They cannot beat {0}.") is { } cannot) return Lang.F("They cannot beat {0}.", cannot[0]);
        if (Shapes(text, "The party cannot beat {0}.") is { } party) return Lang.F("The party cannot beat {0}.", party[0]);
        if (Lang.Zh.TryGetValue(text, out string? exact)) return exact;
        // names (a monster, an effect) in front of " (not yet)" or " on itself (not yet)": keep the name, say the rest
        if (text.EndsWith(" (not yet)", StringComparison.Ordinal)) return text[..^" (not yet)".Length] + Lang.T(" (not yet)");
        if (text.EndsWith(" on itself (not yet)", StringComparison.Ordinal)) return text[..^" on itself (not yet)".Length] + Lang.T(" on itself (not yet)");
        if (text.EndsWith(": its damage (not yet)", StringComparison.Ordinal)) return text[..^": its damage (not yet)".Length] + Lang.T(": its damage (not yet)");
        if (text.EndsWith(" interrupts turns (not yet)", StringComparison.Ordinal)) return text[..^" interrupts turns (not yet)".Length] + Lang.T(" interrupts turns (not yet)");
        if (text.EndsWith(" also changes stats (not yet)", StringComparison.Ordinal)) return text[..^" also changes stats (not yet)".Length] + Lang.T(" also changes stats (not yet)");
        if (text.EndsWith("'s damage (not yet)", StringComparison.Ordinal)) return text[..^"'s damage (not yet)".Length] + Lang.T("'s damage (not yet)");
        if (text.EndsWith("'s effect (not yet)", StringComparison.Ordinal)) return text[..^"'s effect (not yet)".Length] + Lang.T("'s effect (not yet)");
        if (text.EndsWith("'s healing (not yet)", StringComparison.Ordinal)) return text[..^"'s healing (not yet)".Length] + Lang.T("'s healing (not yet)");
        return text;
    }

    /// <summary>Matches a text with {0}, {1}... places against a shape; returns the values, or null.</summary>
    static string[]? Shapes(string text, string shape)
    {
        var parts = shape.Split(new[] { "{0}", "{1}", "{2}", "{3}", "{4}" }, StringSplitOptions.None);
        var values = new List<string>();
        int at = 0;
        if (!text.StartsWith(parts[0], StringComparison.Ordinal)) return null;
        at = parts[0].Length;
        for (int i = 1; i < parts.Length; i++)
        {
            string gap = parts[i];
            int next;
            if (i == parts.Length - 1)
            {
                if (!text[at..].EndsWith(gap, StringComparison.Ordinal)) return null;
                values.Add(text[at..^gap.Length]);
            }
            else
            {
                next = text.IndexOf(gap, at, StringComparison.Ordinal);
                if (next < 0) return null;
                values.Add(text[at..next]);
                at = next + gap.Length;
            }
        }
        return values.ToArray();
    }

    static HBoxContainer Stat(string value, string unit)
    {
        var box = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        box.AddChild(Look.Body(value, 14));
        box.AddChild(Look.Caption(unit));
        return box;
    }

    void Clear()
    {
        foreach (Node n in _row.GetChildren()) { _row.RemoveChild(n); n.QueueFree(); }
    }
}
