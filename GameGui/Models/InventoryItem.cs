namespace GameGui.Models;

public enum ItemId : int
{
    Wood = 0,
    DarkWood = 1,
    Stone = 2,
    IronOre = 3,
    GoldOre = 4,
    Fiber = 5,
    Mushroom = 6,

    // Инструменты (индексы прочности 0..5 -> (int)id - 10)
    AxeWooden = 10,
    AxeStone = 11,
    AxeIron = 12,
    PickaxeWooden = 13,
    PickaxeStone = 14,
    PickaxeIron = 15,

    // Мечи
    SwordWooden = 16,
    SwordStone = 17,
    SwordIron = 18,

    // Зелья и расходники
    PotionHP = 20,
    ArmorShard = 21,
    Dirt = 22,
    Slate = 23,
    Crystal = 24,
    Brick = 25,
    Diamond = 26,
}

public record InventorySlot(ItemId ItemId, int Count);

public static class ItemDatabase
{
    public static string GetName(ItemId id) => id switch
    {
        ItemId.Wood => "Дерево",
        ItemId.DarkWood => "Тёмное дерево",
        ItemId.Stone => "Камень",
        ItemId.IronOre => "Железная руда",
        ItemId.GoldOre => "Золотая руда",
        ItemId.Fiber => "Волокно",
        ItemId.Mushroom => "Гриб",
        ItemId.AxeWooden => "Деревянный топор",
        ItemId.AxeStone => "Каменный топор",
        ItemId.AxeIron => "Железный топор",
        ItemId.PickaxeWooden => "Деревянная кирка",
        ItemId.PickaxeStone => "Каменная кирка",
        ItemId.PickaxeIron => "Железная кирка",
        ItemId.SwordWooden => "Деревянный меч",
        ItemId.SwordStone => "Каменный меч",
        ItemId.SwordIron => "Железный меч",
        ItemId.PotionHP => "Зелье HP",
        ItemId.ArmorShard => "Осколок брони",
        ItemId.Dirt => "Земля",
        ItemId.Slate => "Сланец",
        ItemId.Crystal => "Кристалл",
        ItemId.Brick => "Кирпич",
        ItemId.Diamond => "Алмаз",
        _ => id.ToString()
    };

    public static bool IsGatheringTool(ItemId id) =>
        id is >= ItemId.AxeWooden and <= ItemId.PickaxeIron;

    public static bool IsPickaxe(ItemId? id) => id is >= ItemId.PickaxeWooden and <= ItemId.PickaxeIron;

    public static bool MeetsPickaxeRequirement(ItemId? equipped, ItemId? required) =>
        required is null || (IsPickaxe(equipped) && equipped >= required);

    public static int GetToolDurabilityIndex(ItemId id) =>
        IsGatheringTool(id) ? (int)id - (int)ItemId.AxeWooden : -1;

    public static float GetMaxDurability(ItemId id) => id switch
    {
        ItemId.AxeWooden or ItemId.PickaxeWooden => 30f,
        ItemId.AxeStone or ItemId.PickaxeStone => 65f,
        ItemId.AxeIron or ItemId.PickaxeIron => 140f,
        _ => 0f
    };

    public static float GetMiningDamage(ItemId? tool, int objectTypeId)
    {
        bool isWood = objectTypeId is 0 or 6;
        bool isRockOrOre = objectTypeId is 1 or 2 or 3;
        bool isSoft = objectTypeId is 4 or 5;

        if (isSoft) return 1f;

        return tool switch
        {
            ItemId.AxeWooden => isWood ? 1.0f : isRockOrOre ? 0.5f : 1.0f,
            ItemId.AxeStone => isWood ? 2.0f : isRockOrOre ? 1.0f : 1.0f,
            ItemId.AxeIron => isWood ? 3.0f : isRockOrOre ? 1.5f : 1.0f,
            ItemId.PickaxeWooden => isRockOrOre ? 1.0f : isWood ? 0.3f : 1.0f,
            ItemId.PickaxeStone => isRockOrOre ? 2.0f : isWood ? 0.5f : 1.0f,
            ItemId.PickaxeIron => isRockOrOre ? 4.0f : isWood ? 0.8f : 1.0f,
            _ => isWood ? 0.4f : 0.25f
        };
    }

    public static int GetSwordBonusDamage(ItemId id) => id switch
    {
        ItemId.SwordWooden => 6,
        ItemId.SwordStone => 12,
        ItemId.SwordIron => 22,
        _ => 0
    };
}
