using System;
using System.Collections.Generic;
using System.Linq;

namespace CheatMenu;

/// <summary>One bonus the game's own modifier system understands: a stat on one component of one entity.</summary>
public sealed record StatRef(string StatsType, string Name, string Entity, string Component, double Unit)
{
    /// <summary>More of the stat's context as JSON fields (e.g. "\"Category\": \"MelvorBase:SlayerZones\""), or null.</summary>
    public string? Context { get; init; }
}

/// <summary>A game-wide bonus group (applies to every skill at once).</summary>
public sealed record GlobalRef(string StatGroup, double Unit);

public enum FeatureKind { Toggle, Number }

/// <summary>
/// One bonus the menu can apply. A setting's value is turned into a multiplier; every stat receives
/// Unit x multiplier. A multiplier of 0 means "off" and removes the bonus completely.
/// </summary>
public sealed class Feature
{
    public required string Id { get; init; }
    public required string En { get; init; }
    public FeatureKind Kind { get; init; } = FeatureKind.Number;
    public double Min { get; init; }
    public double Max { get; init; } = 1;
    public double Step { get; init; } = 1;
    /// <summary>Menu value that means "no change".</summary>
    public double Off { get; init; }
    public string Suffix { get; init; } = "";
    public Func<double, double> ToMultiplier { get; init; } = v => v;
    public List<StatRef> Stats { get; init; } = new();
    public List<GlobalRef> Globals { get; init; } = new();
    /// <summary>True for features handled in code instead of the modifier system.</summary>
    public bool Custom { get; init; }
    /// <summary>True for values worked out from the three menu controls (not saved as settings of their own).</summary>
    public bool Derived { get; init; }
    /// <summary>Short explanation shown under the control.</summary>
    public string Hint { get; init; } = "";
}

/// <summary>
/// The whole redesign in one place: two core sliders (刷取强度 S, 掉落爽度 D), the safety toggles behind the
/// two group switches, and the small convenience settings tucked under 更多. Every high multiplier and
/// probability is capped in code here, and again when settings are loaded or set.
/// </summary>
public static class Features
{
    public const string Power = "core.power";
    public const string Drop = "core.drop";

    public const string PresetRaw = "raw";
    public const string PresetLight = "light";
    public const string PresetFun = "fun";
    public const string PresetCustom = "custom";

    public const double MaxPower = 5;
    public const double MaxDrop = 50;
    public const double MaxBankSlots = 10000;
    public const double MaxOfflineHours = 720;
    public const double MaxSkipHours = 24;
    // Internal value used only by the 偷窃必定成功 switch; it is not exposed as a slider.
    public const double AlwaysStealth = 1_000_000;

    static double Percent(double v) => v / 100.0;
    static double Times(double v) => v - 1.0;
    static double Faster(double v) => 1.0 - 1.0 / v;

    static StatRef Player(string stat, double unit) => new("Character", stat, "Combat", "Player", unit);
    static StatRef Combat(string cls, string stat, string component, double unit) => new(cls, stat, "Combat", component, unit);

    static List<StatRef> OnSkills(string stat, double unit, params string[] classes)
    {
        (string Entity, string Class, string Component)[] skills =
        {
            ("Woodcutting", "WoodcuttingAction", "Action"), ("Mining", "MiningAction", "Action"),
            ("Fishing", "FishingAction", "Action"), ("Firemaking", "FiremakingAction", "Action"),
            ("Cooking", "CookingAction", "Action"), ("Smithing", "ArtisanAction", "Action"),
            ("Crafting", "ArtisanAction", "Action"), ("Runecrafting", "ArtisanAction", "Action"),
            ("Fletching", "ArtisanAction", "Action"), ("Beastcrafting", "ArtisanAction", "Action"),
            ("Herblore", "HerbloreAction", "Action"), ("Thieving", "ThievingAction", "Action"),
            ("Agility", "Agility", "Action"), ("Astrology", "AstrologyAction", "Action"),
            ("Hunting", "HuntingAction", "Action"), ("Farming", "FarmingAction", "Passive"),
            ("Ranching", "RanchingAction", "Passive"),
        };
        return skills.Where(s => classes.Contains(s.Class))
                     .Select(s => new StatRef(s.Class, stat, s.Entity, s.Component, unit)).ToList();
    }

    /// <summary>The settings a player can change. These and only these are saved.</summary>
    public static readonly List<Feature> Stored = new()
    {
        new() { Id = Power, En = "刷取强度", Kind = FeatureKind.Number, Min = 1, Max = MaxPower, Step = 1, Off = 1, Suffix = "×",
                Hint = "所有技能统一生效：经验、动作速度、游戏速度、战斗倍率、掉落数量等都由它联动，不再按技能分别设置。" },
        new() { Id = Drop, En = "掉落爽度", Kind = FeatureKind.Number, Min = 0, Max = MaxDrop, Step = 10, Off = 0, Suffix = "%",
                Hint = "统一决定四项概率：双倍产物、材料消耗减少、双倍掉落、补给保留。" },

        // ---- convenience (更多) ----
        new() { Id = "bank.slots", En = "额外仓库格数", Kind = FeatureKind.Number, Min = 0, Max = MaxBankSlots, Step = 50, Off = 0,
                Hint = "在已拥有的仓库格数上追加。", Stats = { new("BankInventory", "FlatMaxStacks", "Bank", "Inventory", 1) } },
        new() { Id = "speed.offlineHours", En = "额外离线时长上限", Kind = FeatureKind.Number, Min = 0, Max = MaxOfflineHours, Step = 1, Off = 0, Suffix = " 小时",
                Hint = "调高可结算的离线进度时长上限。", Stats = { new("OfflineProgress", "FlatOfflineTime", "OfflineProgress", "Component", 3600000) } },

        // ---- combat safety group ----
        new() { Id = "combat.god", En = "无敌模式", Kind = FeatureKind.Toggle, Hint = "战斗里不受到任何伤害。",
                Stats = { Player("AttackDamageNegationChance", 1), Player("PercentDamageTaken", -1) } },
        new() { Id = "combat.noDeathPenalty", En = "死亡无惩罚", Kind = FeatureKind.Toggle, Hint = "死亡不再损失物品。",
                Stats = { Combat("CombatAction", "NoDeathPenalty", "Action", 1) } },
        new() { Id = InfiniteAmmo.Setting, En = "无限弹药", Kind = FeatureKind.Toggle, Hint = "箭矢、弩箭、标枪等弹药不会消耗。",
                Stats = { Combat("AmmoConsumption", "AmmoPreservationChance", "Player", 100) } },
        new() { Id = "combat.infiniteLanterns", En = "无限灯笼", Kind = FeatureKind.Toggle, Hint = "黑暗区域里的灯笼不会熄灭消耗。",
                Stats = { Combat("Equipment", "PreservationChance", "Equipment", 100) } },
        new() { Id = "combat.ignoreImmunity", En = "无视免疫", Kind = FeatureKind.Toggle, Hint = "任何攻击流派都能命中免疫该流派的怪物。",
                Stats = { Combat("Target", "ImmunityFrom", "Enemy", -100) } },
        new() { Id = "combat.noSlayerAreaEffects", En = "无视屠杀者区域惩罚", Kind = FeatureKind.Toggle, Hint = "屠杀者区域不再有负面区域效果。",
                Stats = { Combat("CombatAreas", "DisableAreaEffect", "Areas", 1) with { Context = "\"Category\": \"MelvorBase:SlayerZones\"" } } },
        new() { Id = "combat.slayerFreeReroll", En = "廉价刷新屠杀者任务", Kind = FeatureKind.Toggle, Hint = "更换屠杀者任务只收 1 金币。",
                Stats = { new("SlayerTasks", "PercentRerollCost", "Slayer", "Tasks", -1) } },
        new() { Id = "combat.alwaysSucceed", En = "战斗必胜", Kind = FeatureKind.Toggle,
                Hint = "玩家每次攻击后直接把目标生命清零（未命中也会结算），可配合无敌模式一起用。", Custom = true },

        // ---- thieving & agility safety group ----
        new() { Id = "skills.noStun", En = "偷窃不眩晕", Kind = FeatureKind.Toggle, Hint = "偷窃失败也不会被眩晕。",
                Stats = { new("ThievingAction", "StunAvoidanceChance", "Thieving", "Action", 1) } },
        new() { Id = "skills.thievingNoDamage", En = "偷窃不受伤", Kind = FeatureKind.Toggle, Hint = "偷窃失败不会掉血。",
                Stats = { new("ThievingAction", "DamageAvoidanceChance", "Thieving", "Action", 1) } },
        new() { Id = "skills.thievingAlwaysSucceed", En = "偷窃必定成功", Kind = FeatureKind.Toggle,
                Hint = "把当前目标的成功率强制为 100%，关闭后恢复游戏原本的概率。", Custom = true },
        new() { Id = "skills.agilityNoDamage", En = "灵巧不受伤", Kind = FeatureKind.Toggle, Hint = "灵巧障碍失败不会掉血。",
                Stats = { new("Agility", "AvoidDamageChance", "Agility", "Action", 1) } },
        new() { Id = "skills.agilityKeepReward", En = "灵巧失败保留奖励", Kind = FeatureKind.Toggle, Hint = "灵巧障碍失败也不会丢掉当前奖励。",
                Stats = { new("Agility", "KeepObstacleRewardOnFail", "Agility", "Action", 1) } },
        new() { Id = "skills.agilityAlwaysSucceed", En = "灵巧必定成功", Kind = FeatureKind.Toggle,
                Hint = "当前路线所有障碍（含陷阱）的成功率强制为 100%，关闭后恢复游戏原本的判定。", Custom = true },
    };

    /// <summary>Values worked out from 刷取强度/掉落爽度 and the guarantee toggles; never saved directly.</summary>
    public static readonly List<Feature> Derived = new()
    {
        new() { Id = "bank.sellPrice", En = "出售价格", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { new("ItemSale", "PercentPricePerItem", "Bank", "ItemSales", 1) } },
        new() { Id = "bank.buryReward", En = "埋骨奖励", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { new("ItemBurying", "PercentReward", "Bank", "ItemBurying", 1) } },

        new() { Id = "xp.multiplier", En = "经验倍率", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Globals = { new("GlobalPercentXpGained", 1) } },
        new() { Id = "speed.game", En = "游戏速度", Derived = true, Off = 1, Min = 1, Max = 2, Suffix = "×", Custom = true },
        new() { Id = "speed.actions", En = "技能动作速度", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Faster,
                Globals = { new("GlobalPercentActionInterval", -1) } },
        new() { Id = "speed.spawn", En = "怪物重生速度", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Faster,
                Stats = { Combat("CombatAction", "PercentSpawnInterval", "Action", -1) } },

        new() { Id = "skills.doubling", En = "双倍产物概率", Derived = true, Off = 0, Max = MaxDrop, Suffix = "%", ToMultiplier = Percent,
                Stats = OnSkills("DoublingChance", 1, "WoodcuttingAction", "MiningAction", "FishingAction", "FiremakingAction", "CookingAction",
                                 "ArtisanAction", "HerbloreAction", "ThievingAction", "Agility", "HuntingAction", "FarmingAction", "RanchingAction")
                        .Append(new StatRef("AstrologyAction", "ItemDoublingChance", "Astrology", "Action", 1)).ToList() },
        new() { Id = "skills.cheaper", En = "材料消耗减少", Derived = true, Off = 0, Max = MaxDrop, Suffix = "%", ToMultiplier = Percent,
                Stats = OnSkills("PercentIngredientCost", -1, "ArtisanAction", "CookingAction", "FarmingAction", "FiremakingAction",
                                 "HerbloreAction", "RanchingAction") },
        new() { Id = "skills.instantCut", En = "瞬间砍伐概率", Derived = true, Off = 0, Max = 40, Suffix = "%", ToMultiplier = Percent,
                Stats = { new("WoodcuttingAction", "InstantCutChance", "Woodcutting", "Action", 1) } },
        new() { Id = "skills.quantityPercent", En = "产物数量倍率", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = OnSkills("PercentProductQuantity", 1, "ArtisanAction", "CookingAction", "FarmingAction", "HerbloreAction",
                                 "HuntingAction", "RanchingAction") },
        new() { Id = "skills.quantityFlat", En = "额外产物数量", Derived = true, Off = 0, Max = 10,
                Stats = OnSkills("FlatProductQuantity", 1, "WoodcuttingAction", "MiningAction", "FiremakingAction", "ArtisanAction",
                                 "CookingAction", "FarmingAction", "HerbloreAction", "HuntingAction", "RanchingAction") },
        new() { Id = "skills.thievingStealth", En = "偷窃额外潜行", Derived = true, Off = 0, Max = 5000,
                Stats = { new("ThievingAction", "FlatStealth", "Thieving", "Action", 1) } },
        new() { Id = "skills.thievingFortune", En = "偷窃额外幸运", Derived = true, Off = 0, Max = 100,
                Stats = { new("ThievingAction", "FlatFortune", "Thieving", "Action", 1) } },
        new() { Id = "skills.thievingRareLoot", En = "偷窃稀有战利品概率", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { new("ThievingAction", "PercentRareLootChance", "Thieving", "Action", 1) } },
        new() { Id = "skills.cookingProficiency", En = "烹饪额外熟练度", Derived = true, Off = 0, Max = 100,
                Stats = { new("CookingAction", "FlatProficiency", "Cooking", "Action", 1) } },
        new() { Id = "skills.astroKnowledge", En = "星象知识获取", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { new("AstrologyAction", "PercentKnowledge", "Astrology", "Action", 1) } },

        new() { Id = "combat.damage", En = "造成伤害", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { Player("PercentDamageDealt", 1) } },
        new() { Id = "combat.attackSpeed", En = "攻击速度", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Faster,
                Stats = { Player("PercentAttackInterval", -1) } },
        new() { Id = "combat.accuracy", En = "命中率", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { Player("PercentAccuracyRating", 1) } },
        new() { Id = "combat.maxHp", En = "最大生命值", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { Player("PercentMaxHitpoints", 1) } },
        new() { Id = "combat.lootDouble", En = "双倍掉落概率", Derived = true, Off = 0, Max = MaxDrop, Suffix = "%", ToMultiplier = Percent,
                Stats = { Combat("CombatLoot", "ItemDoublingChance", "Loot", 1), Combat("CombatLoot", "CurrencyDoublingChance", "Loot", 1),
                          Combat("CombatLoot", "BuriableDoublingChance", "Loot", 1) } },
        new() { Id = "combat.keepSupplies", En = "补给保留概率", Derived = true, Off = 0, Max = MaxDrop, Suffix = "%", ToMultiplier = Percent,
                Stats = { Combat("CombatFood", "FoodPreservationChance", "Food", 1), Combat("AmmoConsumption", "AmmoPreservationChance", "Player", 1),
                          Combat("MagicSpell", "RunePreservationChance", "MagicSpells", 1), Combat("Prayer", "CostPreservationChance", "Prayer", 1) } },
        new() { Id = "combat.slayerReward", En = "屠杀者金币奖励", Derived = true, Off = 1, Min = 1, Max = MaxPower, Suffix = "×", ToMultiplier = Times,
                Stats = { new("SlayerTasks", "PercentRewardCurrency", "Slayer", "Tasks", 1) } },
    };

    public static readonly IReadOnlyList<Feature> All = Stored.Concat(Derived).ToList();
    static readonly Dictionary<string, Feature> ById = All.ToDictionary(f => f.Id);

    public static Feature Get(string id) => ById[id];
    public static Feature? Find(string id) => ById.GetValueOrDefault(id);

    public static readonly string[] CombatSafety =
    {
        "combat.god", "combat.noDeathPenalty", InfiniteAmmo.Setting, "combat.infiniteLanterns",
        "combat.ignoreImmunity", "combat.noSlayerAreaEffects", "combat.slayerFreeReroll", "combat.alwaysSucceed",
    };

    public static readonly string[] RogueSafety =
    {
        "skills.noStun", "skills.thievingNoDamage", "skills.thievingAlwaysSucceed",
        "skills.agilityNoDamage", "skills.agilityKeepReward", "skills.agilityAlwaysSucceed",
    };

    static IEnumerable<string> PresetIds => new[] { Power, Drop }.Concat(CombatSafety).Concat(RogueSafety);

    /// <summary>The preset a saved state corresponds to; "custom" once a slider or switch no longer matches.</summary>
    public static string PresetOf(IReadOnlyDictionary<string, double> values)
    {
        foreach (string key in new[] { PresetRaw, PresetLight, PresetFun })
            if (PresetIds.All(id => Math.Abs(Get(values, id) - PresetValues(key).GetValueOrDefault(id)) < 1e-9)) return key;
        return PresetCustom;
    }

    /// <summary>Values for a preset. Only the preset's own ids are included; convenience settings stay as the player set them.</summary>
    public static Dictionary<string, double> PresetValues(string key)
    {
        double power = key switch { PresetLight => 2, PresetFun => MaxPower, _ => 1 };
        double drop = key switch { PresetLight => 20, PresetFun => MaxDrop, _ => 0 };
        var values = new Dictionary<string, double> { [Power] = power, [Drop] = drop };
        if (key == PresetFun) foreach (string id in CombatSafety.Concat(RogueSafety)) values[id] = 1;
        return values;
    }

    public static string PresetName(string key) => key switch
    {
        PresetRaw => "原味",
        PresetLight => "轻快",
        PresetFun => "爽刷",
        _ => "自定义",
    };

    static double Get(IReadOnlyDictionary<string, double> values, string id) =>
        values.TryGetValue(id, out double v) ? v : Get(id).Off;

    static double S(IReadOnlyDictionary<string, double> v) => Math.Clamp(Get(v, Power), 1, MaxPower);
    static double D(IReadOnlyDictionary<string, double> v) => Math.Clamp(Get(v, Drop), 0, MaxDrop);
    static bool On(IReadOnlyDictionary<string, double> v, string id) => Get(v, id) >= 0.5;

    /// <summary>Working out one bonus from the saved state. Every result is clamped again here, even if a hand-edited file says otherwise.</summary>
    public static double DerivedValue(string id, IReadOnlyDictionary<string, double> v)
    {
        double s = S(v), d = D(v);
        return id switch
        {
            "bank.sellPrice" or "bank.buryReward" or "xp.multiplier" or "speed.actions" or "speed.spawn" or "skills.quantityPercent"
                or "skills.thievingRareLoot" or "skills.astroKnowledge" or "combat.attackSpeed" or "combat.maxHp" or "combat.slayerReward" => s,
            "speed.game" => 1 + (s - 1) * 0.25,
            "skills.instantCut" => (s - 1) * 10,
            "skills.quantityFlat" => Math.Round((s - 1) * 2.5, MidpointRounding.AwayFromZero),
            "skills.thievingStealth" => On(v, "skills.thievingAlwaysSucceed") ? AlwaysStealth : (s - 1) * 250,
            "skills.thievingFortune" or "skills.cookingProficiency" => (s - 1) * 25,
            "skills.doubling" or "skills.cheaper" or "combat.lootDouble" or "combat.keepSupplies" => d,
            "combat.damage" or "combat.accuracy" => s,
            _ => Get(id).Off,
        };
    }

    /// <summary>Loads any saved values through the same limits: unknown old ids disappear, numbers are clamped, toggles are 0/1.</summary>
    public static Dictionary<string, double> Sanitize(IReadOnlyDictionary<string, double> raw)
    {
        var clean = new Dictionary<string, double>();
        foreach (Feature f in Stored)
        {
            if (!raw.TryGetValue(f.Id, out double v)) continue;
            double clamped = f.Kind == FeatureKind.Toggle ? (v >= 0.5 ? 1 : 0) : Math.Clamp(v, f.Min, f.Max);
            if (f.Kind == FeatureKind.Number) clamped = Math.Clamp(Math.Round((clamped - f.Min) / f.Step) * f.Step + f.Min, f.Min, f.Max);
            if (f.Id == Power || f.Id == Drop || clamped != f.Off) clean[f.Id] = clamped;
        }
        // A character saved by the old menu has none of the new core ids: keep convenience values that still
        // exist, but start from 原味 instead of suddenly switching cheats on for an existing save.
        if (!clean.ContainsKey(Power)) clean[Power] = 1;
        if (!clean.ContainsKey(Drop)) clean[Drop] = 0;
        return clean;
    }

    public static Dictionary<string, double> Defaults() => PresetValues(PresetFun);
}
