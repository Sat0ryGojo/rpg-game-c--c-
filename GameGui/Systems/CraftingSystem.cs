using System.Collections.Generic;
using GameGui.Models;

namespace GameGui.Systems;

public record Recipe(ItemId Result, int ResultCount, Dictionary<ItemId, int> Ingredients);

public static class CraftingSystem
{
    public static readonly List<Recipe> Recipes = new()
    {
        new(ItemId.AxeWooden, 1, new() { [ItemId.Wood] = 3, [ItemId.Fiber] = 2 }),
        new(ItemId.AxeStone, 1, new() { [ItemId.Wood] = 2, [ItemId.Stone] = 5, [ItemId.Fiber] = 2 }),
        new(ItemId.AxeIron, 1, new() { [ItemId.Wood] = 3, [ItemId.IronOre] = 8, [ItemId.Fiber] = 3 }),

        new(ItemId.PickaxeWooden, 1, new() { [ItemId.Wood] = 3, [ItemId.Fiber] = 2 }),
        new(ItemId.PickaxeStone, 1, new() { [ItemId.Wood] = 2, [ItemId.Stone] = 6, [ItemId.Fiber] = 2 }),
        new(ItemId.PickaxeIron, 1, new() { [ItemId.Wood] = 3, [ItemId.IronOre] = 10, [ItemId.Fiber] = 3 }),

        new(ItemId.SwordWooden, 1, new() { [ItemId.Wood] = 4, [ItemId.Fiber] = 2 }),
        new(ItemId.SwordStone, 1, new() { [ItemId.Wood] = 2, [ItemId.Stone] = 8, [ItemId.Fiber] = 3 }),
        new(ItemId.SwordIron, 1, new() { [ItemId.Wood] = 3, [ItemId.IronOre] = 10, [ItemId.GoldOre] = 4 }),

        new(ItemId.PotionHP, 2, new() { [ItemId.Mushroom] = 3 }),
    };

    public static bool CanCraft(List<InventorySlot> inv, Recipe recipe)
    {
        foreach (var (itemId, required) in recipe.Ingredients)
        {
            int total = 0;
            for (int i = 0; i < inv.Count; i++)
            {
                if (inv[i].ItemId == itemId)
                    total += inv[i].Count;
            }
            if (total < required)
                return false;
        }
        return true;
    }

    public static bool Craft(GameWindow gw, Recipe recipe)
    {
        foreach (var (itemId, required) in recipe.Ingredients)
        {
            if (gw.HasInInventory(itemId, required) == false)
                return false;
        }

        foreach (var (itemId, required) in recipe.Ingredients)
            gw.RemoveFromInventory(itemId, required);

        gw.AddToInventory(recipe.Result, recipe.ResultCount);
        gw.ResetToolDurabilityIfTool(recipe.Result);
        return true;
    }
}
