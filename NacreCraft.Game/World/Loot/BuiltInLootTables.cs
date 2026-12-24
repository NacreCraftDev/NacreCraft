using NacreCraft.Registry;

namespace NacreCraft.Game.World.Loot;

//BuiltInLootTables the built-in loot table ids used by entity drops, maps to vanilla net.minecraft.world.level.storage.loot.BuiltInLootTables
public static class BuiltInLootTables
{
    public static readonly Identifier ChickenLay = Identifier.WithDefaultNamespace("gameplay/chicken_lay");
    public static readonly Identifier SheepShear = Identifier.WithDefaultNamespace("shearing/sheep");
    public static readonly Identifier MooshroomShear = Identifier.WithDefaultNamespace("shearing/mooshroom");
    public static readonly Identifier BoggedShear = Identifier.WithDefaultNamespace("shearing/bogged");
    public static readonly Identifier ChargedCreeper = Identifier.WithDefaultNamespace("charged_creeper/root");

    //Trial chamber and vault built-in loot table keys, aligned with the vanilla BuiltInLootTables constants
    public static readonly ResourceKey<LootTable> TrialChambersReward = LootTableKeys.TrialChambersReward;
    public static readonly ResourceKey<LootTable> TrialChambersRewardCommon = LootTableKeys.TrialChambersRewardCommon;
    public static readonly ResourceKey<LootTable> TrialChambersRewardRare = LootTableKeys.TrialChambersRewardRare;
    public static readonly ResourceKey<LootTable> TrialChambersRewardUnique = LootTableKeys.TrialChambersRewardUnique;
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminous = LootTableKeys.TrialChambersRewardOminous;
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminousCommon =
        LootTableKeys.TrialChambersRewardOminousCommon;
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminousRare = LootTableKeys.TrialChambersRewardOminousRare;
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminousUnique =
        LootTableKeys.TrialChambersRewardOminousUnique;
    public static readonly ResourceKey<LootTable> SpawnerTrialChamberKey = LootTableKeys.SpawnerTrialChamberKey;
    public static readonly ResourceKey<LootTable> SpawnerTrialChamberConsumables = LootTableKeys.SpawnerTrialChamberConsumables;
    public static readonly ResourceKey<LootTable> SpawnerOminousTrialChamberKey = LootTableKeys.SpawnerOminousTrialChamberKey;
    public static readonly ResourceKey<LootTable> SpawnerOminousTrialChamberConsumables =
        LootTableKeys.SpawnerOminousTrialChamberConsumables;
    public static readonly ResourceKey<LootTable> SpawnerTrialItemsToDropWhenOminous =
        LootTableKeys.SpawnerTrialItemsToDropWhenOminous;
    public static readonly ResourceKey<LootTable> EquipmentTrialChamber = LootTableKeys.EquipmentTrialChamber;
    public static readonly ResourceKey<LootTable> EquipmentTrialChamberRanged = LootTableKeys.EquipmentTrialChamberRanged;
    public static readonly ResourceKey<LootTable> EquipmentTrialChamberMelee = LootTableKeys.EquipmentTrialChamberMelee;
}

//LootTableKeys resource-keyed vanilla loot table constants read by loot params, trial spawners and vaults
public static class LootTableKeys
{
    public static readonly ResourceKey<LootTable> SpawnerTrialChamberKey = Key("spawners/trial_chamber/key");
    public static readonly ResourceKey<LootTable> SpawnerTrialChamberConsumables = Key("spawners/trial_chamber/consumables");
    public static readonly ResourceKey<LootTable> SpawnerOminousTrialChamberKey = Key("spawners/ominous/trial_chamber/key");
    public static readonly ResourceKey<LootTable> SpawnerOminousTrialChamberConsumables = Key("spawners/ominous/trial_chamber/consumables");
    public static readonly ResourceKey<LootTable> SpawnerTrialItemsToDropWhenOminous =
        Key("spawners/trial_chamber/items_to_drop_when_ominous");
    public static readonly ResourceKey<LootTable> TrialChambersReward = Key("chests/trial_chambers/reward");
    public static readonly ResourceKey<LootTable> TrialChambersRewardCommon = Key("chests/trial_chambers/reward_common");
    public static readonly ResourceKey<LootTable> TrialChambersRewardRare = Key("chests/trial_chambers/reward_rare");
    public static readonly ResourceKey<LootTable> TrialChambersRewardUnique = Key("chests/trial_chambers/reward_unique");
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminous = Key("chests/trial_chambers/reward_ominous");
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminousCommon =
        Key("chests/trial_chambers/reward_ominous_common");
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminousRare = Key("chests/trial_chambers/reward_ominous_rare");
    public static readonly ResourceKey<LootTable> TrialChambersRewardOminousUnique =
        Key("chests/trial_chambers/reward_ominous_unique");
    public static readonly ResourceKey<LootTable> EquipmentTrialChamber = Key("equipment/trial_chamber");
    public static readonly ResourceKey<LootTable> EquipmentTrialChamberMelee = Key("equipment/trial_chamber_melee");
    public static readonly ResourceKey<LootTable> EquipmentTrialChamberRanged = Key("equipment/trial_chamber_ranged");
    public static readonly ResourceKey<LootTable> BlocksTrialSpawner = Key("blocks/trial_spawner");
    public static readonly ResourceKey<LootTable> BlocksVault = Key("blocks/vault");

    private static ResourceKey<LootTable> Key(string path)
        => ResourceKey<LootTable>.Create(LootTable.RegistryKey, Identifier.WithDefaultNamespace(path));
}
