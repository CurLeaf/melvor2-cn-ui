using System;
using System.Collections.Generic;
using System.Linq;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Data.Items;
using GamesByMalcs.Melvor2.Entities;
using GamesByMalcs.Melvor2.Entities.Bank;

namespace CheatMenu;

/// <summary>One-shot actions: give an item, skip time. Everything else was removed in the redesign.</summary>
public static class Actions
{
    public static BankEntity? Bank(Game game) =>
        game.Entities.TryGetObjectById("MelvorBase:Bank", out GameEntity? e) ? e as BankEntity : null;

    /// <summary>Every item of the running game, alphabetically by name.</summary>
    public static List<Item> Items(Game game) =>
        game.Data.GetDataRegistryOutput<Item>().GetAllObjects()
            .OrderBy(ItemName, StringComparer.OrdinalIgnoreCase).ToList();

    public static string ItemName(Item item) => item.DisplayName.GetPluralText(1);

    public static void AddItem(Game game, Item item, int quantity) => Bank(game)?.Inventory.AddQuantity(item, quantity);

    /// <summary>True when the player has locked this item's stack in the bank (the game's own "do not sell" mark).</summary>
    public static bool IsLocked(BankEntity bank, Item item) => bank.Inventory.Stacks.Any(s => s.Item == item && s.IsLocked);

    /// <summary>Sells through the game's own sale code and releases the price lookup it needs afterwards.</summary>
    public static void Sell(BankEntity bank, Item item, int quantity)
    {
        var stats = bank.ItemSales.GetItemStats(item);
        try { bank.ItemSales.SellItem(item, stats, quantity); }
        finally { stats.Destroy(); }
    }

    /// <summary>Skip time as if the game was closed. One click is capped at 24 hours, whatever the caller passes.</summary>
    public static void RunOfflineHours(Game game, double hours)
    {
        double safe = Math.Clamp(double.IsFinite(hours) ? hours : 0, 0, Features.MaxSkipHours);
        if (safe > 0) game.RequestOfflineHours(safe);
    }
}
