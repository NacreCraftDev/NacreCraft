using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//ToolMaterial a tool material's durability/speed/damage/enchantment values, maps to vanilla net.minecraft.world.item.ToolMaterial
//The vanilla applyToolProperties/applySwordProperties builders are not ported: NC's Item.Properties has no component/attribute builders yet
public sealed record ToolMaterial(
    TagKey<Block> IncorrectBlocksForDrops,
    int Durability,
    float Speed,
    float AttackDamageBonus,
    int EnchantmentValue,
    TagKey<Item> RepairItems)
{
    private static TagKey<Block> BlockTag(string path) =>
        TagKey<Block>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace(path));

    private static TagKey<Item> ItemTag(string path) =>
        TagKey<Item>.Create(Registries.ITEM, Identifier.WithDefaultNamespace(path));

    public static readonly ToolMaterial Wood = new(BlockTag("incorrect_for_wooden_tool"), 59, 2.0f, 0.0f, 15,
        ItemTag("wooden_tool_materials"));
    public static readonly ToolMaterial Stone = new(BlockTag("incorrect_for_stone_tool"), 131, 4.0f, 1.0f, 5,
        ItemTag("stone_tool_materials"));
    public static readonly ToolMaterial Copper = new(BlockTag("incorrect_for_copper_tool"), 190, 5.0f, 1.0f, 13,
        ItemTag("copper_tool_materials"));
    public static readonly ToolMaterial Iron = new(BlockTag("incorrect_for_iron_tool"), 250, 6.0f, 2.0f, 14,
        ItemTag("iron_tool_materials"));
    public static readonly ToolMaterial Diamond = new(BlockTag("incorrect_for_diamond_tool"), 1561, 8.0f, 3.0f, 10,
        ItemTag("diamond_tool_materials"));
    public static readonly ToolMaterial Gold = new(BlockTag("incorrect_for_gold_tool"), 32, 12.0f, 0.0f, 22,
        ItemTag("gold_tool_materials"));
    public static readonly ToolMaterial Netherite = new(BlockTag("incorrect_for_netherite_tool"), 2031, 9.0f, 4.0f, 15,
        ItemTag("netherite_tool_materials"));
}
