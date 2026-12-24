using NacreCraft.Codec;
using NacreCraft.Registry;
using LootTableType = NacreCraft.Game.World.Loot.LootTable;

namespace NacreCraft.Game.World.Entity;

//EquipmentTable a loot table plus per-slot drop chances for mob equipment, maps to vanilla net.minecraft.world.entity.EquipmentTable
public sealed record EquipmentTable(ResourceKey<LootTableType> Table, IReadOnlyDictionary<EquipmentSlot, float> SlotDropChances)
{
    private static readonly Codec<float> NonNegativeFloat = Codecs.Float.ComapFlatMap(
        value => value >= 0.0f && !float.IsNaN(value)
            ? DataResult<float>.Success(value)
            : DataResult<float>.Error(() => $"Drop chance must be non-negative, got {value}"),
        value => value);

    //DROP_CHANCES_CODEC accepts either one chance applied to every slot or a slot-name map, maps to vanilla EquipmentTable.DROP_CHANCES_CODEC
    public static readonly Codec<IReadOnlyDictionary<EquipmentSlot, float>> DROP_CHANCES_CODEC =
        new EquipmentDropChancesCodec(NonNegativeFloat);

    public static readonly Codec<EquipmentTable> CODEC =
        RecordCodecBuilder.Of2<EquipmentTable, ResourceKey<LootTableType>,
            IReadOnlyDictionary<EquipmentSlot, float>>(
            LootTableType.KEY_CODEC.FieldOf("loot_table")
                .ForGetter<EquipmentTable, ResourceKey<LootTableType>>(equipment => equipment.Table),
            DROP_CHANCES_CODEC.OptionalFieldOf("slot_drop_chances", new Dictionary<EquipmentSlot, float>())
                .ForGetter<EquipmentTable, IReadOnlyDictionary<EquipmentSlot, float>>(equipment => equipment.SlotDropChances),
            (table, chances) => new EquipmentTable(table, chances));

    public EquipmentTable(ResourceKey<LootTableType> table, float dropChance)
        : this(table, Enum.GetValues<EquipmentSlot>().ToDictionary(slot => slot, _ => dropChance))
    {
    }

    //Vanilla-style accessors
    public ResourceKey<LootTableType> LootTable => Table;
    public IReadOnlyDictionary<EquipmentSlot, float> SlotDropChancesMap => SlotDropChances;
}

//EquipmentDropChancesCodec encodes the shorthand float or per-slot chance map
internal sealed class EquipmentDropChancesCodec : ScalarCodec<IReadOnlyDictionary<EquipmentSlot, float>>
{
    private readonly Codec<float> _chanceCodec;

    public EquipmentDropChancesCodec(Codec<float> chanceCodec) => _chanceCodec = chanceCodec;

    public override DataResult<IReadOnlyDictionary<EquipmentSlot, float>> Parse<U>(DynamicOps<U> ops, U input)
    {
        var number = ops.GetNumberValue(input);
        if (number.Result().IsPresent)
        {
            var chance = (float)number.GetOrThrow();
            var uniformResult = _chanceCodec.Parse(ops, input);
            if (!uniformResult.Result().IsPresent)
                return DataResult<IReadOnlyDictionary<EquipmentSlot, float>>.Error(() => "drop chance must be non-negative");
            var uniform = new Dictionary<EquipmentSlot, float>();
            foreach (var slot in Enum.GetValues<EquipmentSlot>()) uniform[slot] = chance;
            return DataResult<IReadOnlyDictionary<EquipmentSlot, float>>.Success(uniform);
        }

        var values = ops.GetMapValues(input);
        if (!values.Result().IsPresent)
            return DataResult<IReadOnlyDictionary<EquipmentSlot, float>>.Error(() => "slot_drop_chances must be a number or a slot map");
        var map = new Dictionary<EquipmentSlot, float>();
        foreach (var pair in values.GetOrThrow())
        {
            var slotResult = EquipmentSlotExtensions.Codec.Parse(ops, pair.First);
            if (!slotResult.Result().IsPresent)
                return DataResult<IReadOnlyDictionary<EquipmentSlot, float>>.Error(() => "unknown equipment slot in drop chances");
            var chanceResult = _chanceCodec.Parse(ops, pair.Second);
            if (!chanceResult.Result().IsPresent)
                return DataResult<IReadOnlyDictionary<EquipmentSlot, float>>.Error(() => "drop chance must be non-negative");
            map[slotResult.GetOrThrow()] = chanceResult.GetOrThrow();
        }
        return DataResult<IReadOnlyDictionary<EquipmentSlot, float>>.Success(map);
    }

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, IReadOnlyDictionary<EquipmentSlot, float> value)
    {
        var allSlots = Enum.GetValues<EquipmentSlot>();
        if (allSlots.All(value.ContainsKey) && value.Values.Distinct().Count() == 1)
            return _chanceCodec.EncodeStart(ops, value.Values.First());
        var entries = new List<Pair<U, U>>();
        foreach (var pair in value)
        {
            var key = EquipmentSlotExtensions.Codec.EncodeStart(ops, pair.Key);
            var chance = _chanceCodec.EncodeStart(ops, pair.Value);
            if (!key.Result().IsPresent || !chance.Result().IsPresent)
                return DataResult<U>.Error(() => "failed to encode slot drop chances");
            entries.Add(new Pair<U, U>(key.GetOrThrow(), chance.GetOrThrow()));
        }
        return DataResult<U>.Success(ops.CreateMap(entries));
    }
}
