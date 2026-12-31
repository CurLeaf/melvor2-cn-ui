using System.Collections.Generic;
using System.Linq;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.Entities.Combat;
using Godot;

namespace OneStyle;

/// <summary>What a monster's Normal, Champion and Unique versions drop of rare items, for the Elites window.</summary>
public static partial class RareItems
{
    public static void HookWindow() => Elites.DropLines = DropLines;

    /// <summary>The item level a drop of this monster gets now: +5 while it is your Slayer task, as the real drop.</summary>
    public static int PreviewItemLevel(Enemy enemy) => enemy.CombatLevel + (Elites.OnSlayerTask(enemy) ? 5 : 0);

    /// <summary>Which game items a rare drop is made from: not the monster's own drops, any gear of about its level.</summary>
    public static string PoolLine(int iLvl, bool inDrops = false)
    {
        if (s_game is not { } game) return "";
        List<Item> pool = Window(game, iLvl, DropStyle());
        if (pool.Count == 0) return "";
        int lo = pool.Min(PoolLevelOf), hi = pool.Max(PoolLevelOf);
        var slots = pool.Select(SlotOf).Distinct().OrderBy(x => x).ToList();
        string style = DropStyle() != "" ? Localize.F(" 仅限你职业风格的武器（{0}）。", Classes.Name(Patches.Current)) : "";
        string level = lo == hi ? Localize.F("等级 {0}", lo) : Localize.F("等级 {0}-{1}", lo, hi);
        return Localize.F("由 {0} 件{1}游戏物品之一制成（{2}），并非来自此怪物自身掉落："
             + "{3} 个栏位等概率，再从中选取该栏位的物品。{4}", pool.Count, level, string.Join(", ", slots), slots.Count, style)
             + (inDrops ? "" : Localize.T(" 列表在此怪物的掉落中（宝箱按钮）。"));
    }

    static IEnumerable<(string Text, Color Color, Texture2D? Icon)> DropLines(Enemy enemy, EliteTier tier)
    {
        int iLvl = PreviewItemLevel(enemy);
        int best = BestTier(iLvl);
        string task = iLvl > enemy.CombatLevel ? Localize.T("（+5：你的屠杀者任务）") : "";
        switch (tier)
        {
            case EliteTier.Normal:
                var (pm, pr) = NormalChances();
                yield return (Localize.F("稀有掉落：每次击杀魔法 {0:0.##}%、稀有 {1:0.##}%  ·  物品等级 {2}{3}，词缀最高 T{4}", pm * 100, pr * 100, iLvl, task, best), Colors[Rarity.Rare], null);
                break;
            case EliteTier.Champion:
                yield return (Localize.T("Rare drops: 1 item (Magic 60%, Rare 33%, Rare with 4 affixes 7%)"), Colors[Rarity.Magic], null);
                break;
            case EliteTier.Unique:
                yield return (Localize.T("Rare drops: 2 items (1 Rare, 1 as a Champion's)"), Colors[Rarity.Rare], null);
                if (Uniques.ForMonster(enemy.Id) is { } u)
                {
                    double chance = Uniques.ChanceNow(u);
                    yield return (Localize.F("独特物品：{0}（{1}）。几率：每次独特击杀 {2:0.#}%。", u.Name, u.Slot, chance * 100),
                        Colors[Rarity.Unique], Uniques.IconOf(u));
                    foreach (UniqueStat s in u.Stats) yield return ("   " + Localize.T(s.Text), new Color(1f, 0.78f, 0.55f), null);
                    if (u.MechanicName != "") yield return ($"   {Localize.T(u.MechanicName)}：{Localize.T(u.Mechanic)}", new Color(1f, 0.78f, 0.55f), null);
                }
                break;
        }
    }
}
