using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Loot;
using NacreCraft.Nbt;
using NacreCraft.Registry;
using LootTableType = NacreCraft.Game.World.Loot.LootTable;

namespace NacreCraft.Game.World.Level.Block;

//VaultConfig runtime configuration of one vault, maps to vanilla net.minecraft.world.level.block.entity.vault.VaultConfig
public sealed record VaultConfig(
    ResourceKey<LootTableType> LootTable,
    double ActivationRange,
    double DeactivationRange,
    ItemStack KeyItem,
    Optional<ResourceKey<LootTableType>> OverrideLootTableToDisplay,
    PlayerDetector PlayerDetector,
    PlayerDetector.EntitySelector EntitySelector)
{
    public const string TagName = "config";

    public static readonly VaultConfig DEFAULT = new(
        LootTableKeys.TrialChambersReward,
        4.0,
        4.5,
        CreateDefaultKeyItem(),
        Optional<ResourceKey<LootTableType>>.Empty(),
        PlayerDetector.IncludingCreativePlayers,
        PlayerDetector.EntitySelector.SelectFromLevel);

    public VaultConfig(ResourceKey<LootTableType> lootTable, double activationRange, double deactivationRange,
        ItemStack keyItem, Optional<ResourceKey<LootTableType>> overrideLootTableToDisplay)
        : this(lootTable, activationRange, deactivationRange, keyItem, overrideLootTableToDisplay,
            PlayerDetector.IncludingCreativePlayers, PlayerDetector.EntitySelector.SelectFromLevel)
    {
    }

    private static ItemStack CreateDefaultKeyItem()
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("trial_key"))
                   ?? throw new InvalidOperationException("Built-in trial_key item is not registered");
        return new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
    }

    public DataResult<VaultConfig> Validate()
        => ActivationRange > DeactivationRange
            ? DataResult<VaultConfig>.Error(() =>
                $"Activation range must ({ActivationRange}) be less or equal to deactivation range ({DeactivationRange})")
            : DataResult<VaultConfig>.Success(this);

    public void Write(CompoundTag tag)
    {
        tag.PutString("loot_table", LootTable.Identifier.ToString());
        tag.PutDouble("activation_range", ActivationRange);
        tag.PutDouble("deactivation_range", DeactivationRange);
        if (!KeyItem.IsEmpty()) ItemStack.WriteNbt(tag, "key_item", KeyItem);
        if (OverrideLootTableToDisplay.IsPresent)
            tag.PutString("override_loot_table_to_display", OverrideLootTableToDisplay.Get().Identifier.ToString());
    }

    public static VaultConfig Read(CompoundTag tag)
    {
        var lootTable = ParseLootTable(tag.GetString("loot_table")?.Value) ?? LootTableKeys.TrialChambersReward;
        var activationRange = tag.GetDouble("activation_range") is { } activation ? activation.Value : 4.0;
        var deactivationRange = tag.GetDouble("deactivation_range") is { } deactivation ? deactivation.Value : 4.5;
        var keyItem = tag.GetCompound("key_item") is { } keyTag ? ItemStack.ReadNbt(keyTag) : ItemStack.Empty;
        var overrideTable = ParseLootTable(tag.GetString("override_loot_table_to_display")?.Value);
        var config = new VaultConfig(lootTable, activationRange, deactivationRange, keyItem,
            overrideTable is { } table
                ? Optional<ResourceKey<LootTableType>>.Of(table)
                : Optional<ResourceKey<LootTableType>>.Empty());
        return config.Validate().GetOrThrow();
    }

    private static ResourceKey<LootTableType>? ParseLootTable(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var id = Identifier.TryParse(text);
        return id is null ? null : ResourceKey<LootTableType>.Create(LootTableType.RegistryKey, id.Value);
    }
}
