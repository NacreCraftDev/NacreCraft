using NacreCraft.Codec;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Entity.Npc.Villager;

//VillagerData villager type, profession and level, maps to vanilla net.minecraft.world.entity.npc.villager.VillagerData
public sealed class VillagerData : IEquatable<VillagerData>
{
    public const int MinVillagerLevel = 1;
    public const int MaxVillagerLevel = 5;
    public static readonly ResourceKey<VillagerType> DefaultType = VillagerType.PLAINS;
    private static readonly int[] NextLevelXpThresholds = { 0, 10, 70, 150, 250 };

    public Holder<VillagerType> Type { get; }
    public Holder<VillagerProfession> Profession { get; }
    public int Level { get; }

    public VillagerData(Holder<VillagerType> type, Holder<VillagerProfession> profession, int level)
    {
        Type = type;
        Profession = profession;
        Level = Math.Max(MinVillagerLevel, level);
    }

    public static readonly Codec<VillagerData> CODEC = RecordCodecBuilder.Of3(
        HolderSetCodecs.VillagerTypeRef.OptionalFieldOf("type", DefaultTypeHolder())
            .ForGetter((VillagerData value) => value.Type),
        HolderSetCodecs.VillagerProfessionRef.OptionalFieldOf("profession", DefaultProfessionHolder())
            .ForGetter((VillagerData value) => value.Profession),
        Codecs.Int.OptionalFieldOf("level", 1).ForGetter((VillagerData value) => value.Level),
        (type, profession, level) => new VillagerData(type, profession, level));

    public static readonly StreamCodec<RegistryFriendlyByteBuf, VillagerData> STREAM_CODEC = StreamCodecs.Composite(
        ByteBufCodecs.Holder(Registries.VILLAGER_TYPE), (VillagerData value) => value.Type,
        ByteBufCodecs.Holder(Registries.VILLAGER_PROFESSION), (VillagerData value) => value.Profession,
        ByteBufCodecs.VarInt, (VillagerData value) => value.Level,
        (type, profession, level) => new VillagerData(type, profession, level));

    private static Holder<VillagerType> DefaultTypeHolder()
        => BuiltInRegistries.VILLAGER_TYPE.GetOrCreateHolder(Identifier.WithDefaultNamespace("plains"));

    private static Holder<VillagerProfession> DefaultProfessionHolder()
        => BuiltInRegistries.VILLAGER_PROFESSION.GetOrCreateHolder(Identifier.WithDefaultNamespace("none"));

    public static VillagerData CreateDefault() => new(DefaultTypeHolder(), DefaultProfessionHolder(), MinVillagerLevel);

    public VillagerData WithType(Holder<VillagerType> type) => new(type, Profession, Level);

    public VillagerData WithType(HolderLookupProvider registries, ResourceKey<VillagerType> type)
        => WithType(registries.LookupOrThrow(Registries.VILLAGER_TYPE).Get(type)
                    ?? BuiltInRegistries.VILLAGER_TYPE.GetOrCreateHolder(type.Identifier));

    public VillagerData WithProfession(Holder<VillagerProfession> profession)
        => new(Type, profession, Level);

    public VillagerData WithProfession(HolderLookupProvider registries, ResourceKey<VillagerProfession> profession)
        => WithProfession(registries.LookupOrThrow(Registries.VILLAGER_PROFESSION).Get(profession)
                          ?? BuiltInRegistries.VILLAGER_PROFESSION.GetOrCreateHolder(profession.Identifier));

    public VillagerData WithLevel(int level) => new(Type, Profession, level);

    public static int GetMinXpPerLevel(int level)
        => CanLevelUp(level) ? NextLevelXpThresholds[level - 1] : 0;

    public static int GetMaxXpPerLevel(int level)
        => CanLevelUp(level) ? NextLevelXpThresholds[level] : 0;

    public static bool CanLevelUp(int currentLevel)
        => currentLevel >= MinVillagerLevel && currentLevel < MaxVillagerLevel;

    public bool Equals(VillagerData? other)
        => other is not null && ReferenceEquals(Type.Value, other.Type.Value)
           && ReferenceEquals(Profession.Value, other.Profession.Value) && Level == other.Level;

    public override bool Equals(object? obj) => Equals(obj as VillagerData);

    public override int GetHashCode() => HashCode.Combine(Type.Value, Profession.Value, Level);

    public override string ToString() => $"{Type.RegisteredName}:{Profession.RegisteredName}:{Level}";
}
