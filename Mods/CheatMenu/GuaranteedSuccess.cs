using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Entities;
using GamesByMalcs.Melvor2.Entities.Agility;
using GamesByMalcs.Melvor2.Entities.Combat;
using GamesByMalcs.Melvor2.Entities.Thieving;
using GamesByMalcs.Melvor2.Stats.Nodes;

namespace CheatMenu;

/// <summary>
/// Makes the "必定成功 / 战斗必胜" switches real instead of only putting a huge number into the normal formulas:
/// - 偷窃: every active recipe's SuccessChance node is forced to 1.0.
/// - 灵巧: the current route's obstacles get TrapSuccessChance = 1.0 and a very low difficulty, so both traps
///   and technique obstacles pass their own GetSuccessChance checks at 100%.
/// - 战斗: on each player attack event, the enemy's health is set to zero. This also triggers on a miss, and the
///   game's normal death tick then fires Died/Killed so loot, experience and the next spawn work as usual.
/// Forced nodes are recomputed from the game's own formulas when the toggle is turned off.
/// </summary>
public static class GuaranteedSuccess
{
    const string ThievingToggle = "skills.thievingAlwaysSucceed";
    const string AgilityToggle = "skills.agilityAlwaysSucceed";
    const string CombatToggle = "combat.alwaysSucceed";
    const double AgilityEasyDifficulty = -1_000_000.0;

    static readonly FieldInfo? s_value = typeof(ValueStatNode<double>).GetField("<Value>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

    static ThievingActionComponent? s_thieving;
    static AgilityActionComponent? s_agility;
    static CombatActionComponent? s_combat;
    static readonly Dictionary<object, Type> s_forced = new();

    public static void Bind(Game game)
    {
        Unhook();
        s_thieving = Find<ThievingActionComponent>(game, "MelvorBase:Thieving");
        s_agility = Find<AgilityActionComponent>(game, "MelvorBase:Agility");
        s_combat = Find<CombatActionComponent>(game, "MelvorBase:Combat");
        if (s_thieving != null)
        {
            s_thieving.SelectedRecipesChanged += OnThievingChanged;
        }
        if (s_agility != null)
        {
            s_agility.CurrentPathChanged += OnAgilityChanged;
            s_agility.ObstacleAttempted += OnAgilityChanged;
        }
        if (s_combat != null)
        {
            try { s_combat.Player.Attacked += PlayerAttacked; }
            catch (Exception e) { Engine.Log("战斗必胜：无法挂接攻击事件：" + e.Message); }
        }
        Refresh();
    }

    static void OnThievingChanged(object? sender, EventArgs e) => ApplyThieving();
    static void OnAgilityChanged(object? sender, EventArgs e) => ApplyAgility();

    static T? Find<T>(Game game, string id) where T : class
    {
        try
        {
            if (!game.Entities.TryGetObjectById(id, out GameEntity? entity) || entity == null) return null;
            return entity.Components.Values.OfType<T>().FirstOrDefault();
        }
        catch (Exception e) { Engine.Log("必定成功：找不到组件 " + id + "：" + e.Message); return null; }
    }

    static void Unhook()
    {
        if (s_combat != null)
        {
            try { s_combat.Player.Attacked -= PlayerAttacked; }
            catch { }
        }
        if (s_thieving != null)
        {
            try { s_thieving.SelectedRecipesChanged -= OnThievingChanged; }
            catch { }
        }
        if (s_agility != null)
        {
            try
            {
                s_agility.CurrentPathChanged -= OnAgilityChanged;
                s_agility.ObstacleAttempted -= OnAgilityChanged;
            }
            catch { }
        }
        s_thieving = null;
        s_agility = null;
        s_combat = null;
        Restore();
    }

    static void PlayerAttacked(object? sender, AttackEventArgs e)
    {
        if (!Engine.IsActive(CombatToggle) || e.Defender == null || !e.Defender.IsEnemy) return;
        try
        {
            if (e.Defender.Health.Current > 0) e.Defender.Health.Set(0);
        }
        catch (Exception ex) { Engine.Log("战斗必胜：无法结算击杀：" + ex.Message); }
    }

    /// <summary>Call every frame; cheap when both passive success toggles are off.</summary>
    public static void Tick()
    {
        if (s_thieving == null && s_agility == null) return;
        ApplyThieving();
        ApplyAgility();
    }

    /// <summary>Call after a toggle changed, so the change takes effect before the next roll.</summary>
    public static void Refresh()
    {
        if (s_thieving == null && s_agility == null) return;
        ApplyThieving();
        ApplyAgility();
    }

    static void ApplyThieving()
    {
        if (s_thieving == null) return;
        if (!Engine.IsActive(ThievingToggle))
        {
            RestoreIf(c => c == typeof(ActiveThievingRecipe));
            return;
        }
        try
        {
            foreach (ActiveThievingRecipe recipe in s_thieving.ActiveRecipes.Values)
                Force(recipe.Stats.SuccessChance, 1.0, typeof(ActiveThievingRecipe));
            if (s_thieving.CurrentRecipe is { } current) Force(current.Stats.SuccessChance, 1.0, typeof(ActiveThievingRecipe));
        }
        catch (Exception e) { Engine.Log("偷窃必定成功应用失败：" + e.Message); }
    }

    static void ApplyAgility()
    {
        if (s_agility == null) return;
        if (!Engine.IsActive(AgilityToggle))
        {
            RestoreIf(c => c == typeof(ActiveAgilityObstacle));
            return;
        }
        try
        {
            ActiveAgilityCoursePath? path = s_agility.CurrentPath;
            if (path == null) return;
            foreach (ActiveAgilityObstacle obstacle in path.Obstacles)
            {
                Force(obstacle.Stats.TrapSuccessChance, 1.0, typeof(ActiveAgilityObstacle));
                // GetSuccessChance uses max(0, difficulty - techniqueLevel + 1) as the failure exponent;
                // a sufficiently negative difficulty makes that exponent zero, so the result is exactly 1.0
                // even with technique level 0 (a difficulty of 0 would still give 0.95^0.5 = 97.5%).
                Force(obstacle.Stats.ObstacleDifficulty, AgilityEasyDifficulty, typeof(ActiveAgilityObstacle));
            }
        }
        catch (Exception e) { Engine.Log("灵巧必定成功应用失败：" + e.Message); }
    }

    static void Force(ValueStatNode<double>? node, double value, Type owner)
    {
        if (node == null || s_value == null) return;
        try
        {
            s_forced[node] = owner;
            s_value.SetValue(node, value);
        }
        catch (Exception e) { Engine.Log("必定成功：无法写入判定值：" + e.Message); }
    }

    static void RestoreIf(Func<Type, bool> belongs)
    {
        foreach (object node in s_forced.Where(kv => belongs(kv.Value)).Select(kv => kv.Key).ToList())
        {
            RestoreNode(node);
            s_forced.Remove(node);
        }
    }

    static void Restore()
    {
        foreach (object node in s_forced.Keys.ToList()) RestoreNode(node);
        s_forced.Clear();
    }

    static void RestoreNode(object node)
    {
        try
        {
            // ComputedValueStatNode.OnUpdate recomputes Value from the game's own formula and raises the change event.
            node.GetType().GetMethod("OnUpdate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(node, null);
        }
        catch (Exception e) { Engine.Log("必定成功：恢复判定值失败：" + e.Message); }
    }
}
