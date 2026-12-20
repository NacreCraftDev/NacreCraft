namespace NacreCraft.Registry;

//EnchantmentTags built-in tag keys, maps to vanilla net.minecraft.tags.EnchantmentTags
public static class EnchantmentTags
{
    public static readonly TagKey<Enchantment> TOOLTIP_ORDER = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("tooltip_order"));
    public static readonly TagKey<Enchantment> ARMOR_EXCLUSIVE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("exclusive_set/armor"));
    public static readonly TagKey<Enchantment> BOOTS_EXCLUSIVE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("exclusive_set/boots"));
    public static readonly TagKey<Enchantment> BOW_EXCLUSIVE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("exclusive_set/bow"));
    public static readonly TagKey<Enchantment> CROSSBOW_EXCLUSIVE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("exclusive_set/crossbow"));
    public static readonly TagKey<Enchantment> DAMAGE_EXCLUSIVE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("exclusive_set/damage"));
    public static readonly TagKey<Enchantment> MINING_EXCLUSIVE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("exclusive_set/mining"));
    public static readonly TagKey<Enchantment> RIPTIDE_EXCLUSIVE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("exclusive_set/riptide"));
    public static readonly TagKey<Enchantment> TRADEABLE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("tradeable"));
    public static readonly TagKey<Enchantment> DOUBLE_TRADE_PRICE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("double_trade_price"));
    public static readonly TagKey<Enchantment> IN_ENCHANTING_TABLE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("in_enchanting_table"));
    public static readonly TagKey<Enchantment> ON_MOB_SPAWN_EQUIPMENT = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("on_mob_spawn_equipment"));
    public static readonly TagKey<Enchantment> ON_TRADED_EQUIPMENT = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("on_traded_equipment"));
    public static readonly TagKey<Enchantment> ON_RANDOM_LOOT = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("on_random_loot"));
    public static readonly TagKey<Enchantment> CURSE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("curse"));
    public static readonly TagKey<Enchantment> SMELTS_LOOT = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("smelts_loot"));
    public static readonly TagKey<Enchantment> PREVENTS_BEE_SPAWNS_WHEN_MINING = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("prevents_bee_spawns_when_mining"));
    public static readonly TagKey<Enchantment> PREVENTS_DECORATED_POT_SHATTERING = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("prevents_decorated_pot_shattering"));
    public static readonly TagKey<Enchantment> PREVENTS_ICE_MELTING = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("prevents_ice_melting"));
    public static readonly TagKey<Enchantment> PREVENTS_INFESTED_SPAWNS = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("prevents_infested_spawns"));
    public static readonly TagKey<Enchantment> TREASURE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("treasure"));
    public static readonly TagKey<Enchantment> NON_TREASURE = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("non_treasure"));
    public static readonly TagKey<Enchantment> TRADES_DESERT_COMMON = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("trades/desert_common"));
    public static readonly TagKey<Enchantment> TRADES_JUNGLE_COMMON = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("trades/jungle_common"));
    public static readonly TagKey<Enchantment> TRADES_PLAINS_COMMON = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("trades/plains_common"));
    public static readonly TagKey<Enchantment> TRADES_SAVANNA_COMMON = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("trades/savanna_common"));
    public static readonly TagKey<Enchantment> TRADES_SNOW_COMMON = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("trades/snow_common"));
    public static readonly TagKey<Enchantment> TRADES_SWAMP_COMMON = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("trades/swamp_common"));
    public static readonly TagKey<Enchantment> TRADES_TAIGA_COMMON = TagKey<Enchantment>.Create(Registries.ENCHANTMENT, Identifier.WithDefaultNamespace("trades/taiga_common"));
}
