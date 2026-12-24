using NacreCraft.Codec;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//EntitySubPredicates entity sub-predicate registration, maps to vanilla net.minecraft.advancements.predicates.entity.EntitySubPredicates
//Registry names and registration order follow vanilla; every sub-predicate codec is registered here
public static class EntitySubPredicates
{
    //Bootstrap registers every entity sub-predicate into ENTITY_SUB_PREDICATE_TYPE in vanilla registration order
    public static void Bootstrap()
    {
        Register("entity_type", EntityTypePredicate.Codec);
        Register("location", EntityLocationPredicate.Codec);
        Register("stepping_on", SteppingOnPredicate.Codec);
        Register("movement_affected_by", MovementAffectedByPredicate.Codec);
        Register("distance", DistanceToPlayerPredicate.Codec);
        Register("movement", MovementPredicate.Codec);
        Register("effects", EntityEffectsPredicate.Codec);
        Register("nbt", EntityNbtPredicate.Codec);
        Register("flags", EntityFlagsPredicate.Codec);
        Register("equipment", EntityEquipmentPredicate.Codec);
        Register("periodic_tick", PeriodicEntityTickPredicate.Codec);
        Register("vehicle", VehiclePredicate.Codec);
        Register("passenger", PassengerPredicate.Codec);
        Register("targeted_entity", TargetedEntityPredicate.Codec);
        Register("team", TeamPredicate.Codec);
        Register("slots", EntitySlotsPredicate.Codec);
        Register("components", EntityExactDataComponentsPredicate.Codec);
        Register("predicates", EntityPartialComponentsPredicate.Codec);
        Register("entity_tags", EntityTagPredicate.Codec);
        Register("type_specific/lightning", LightningBoltPredicate.Codec);
        Register("type_specific/fishing_hook", FishingHookPredicate.Codec);
        Register("type_specific/player", PlayerPredicate.Codec);
        Register("type_specific/cube_mob", CubeMobPredicate.Codec);
        Register("type_specific/raider", RaiderPredicate.Codec);
        Register("type_specific/sheep", SheepPredicate.Codec);
    }

    //Register adapts a concrete sub-predicate's codec into the interface version and registers it by name
    private static void Register<T>(string name, Codec<T> codec) where T : class, EntitySubPredicate
        => Registry<Codec<NacreCraft.Registry.EntitySubPredicate>>.Register(
            BuiltInRegistries.ENTITY_SUB_PREDICATE_TYPE, name, new EntitySubPredicateCodecAdapter<T>(codec));
}

//EntitySubPredicateCodecAdapter adapts a concrete sub-predicate type's codec into the registry interface version, for the sub-predicate registry to dispatch
internal sealed class EntitySubPredicateCodecAdapter<T> : ScalarCodec<NacreCraft.Registry.EntitySubPredicate>
    where T : class, EntitySubPredicate
{
    private readonly Codec<T> _inner;

    public EntitySubPredicateCodecAdapter(Codec<T> inner) => _inner = inner;

    public override DataResult<NacreCraft.Registry.EntitySubPredicate> Parse<U>(DynamicOps<U> ops, U input)
        => _inner.Parse(ops, input).Map(value => (NacreCraft.Registry.EntitySubPredicate)value);

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, NacreCraft.Registry.EntitySubPredicate value)
        => value is T typed
            ? _inner.EncodeStart(ops, typed)
            : DataResult<U>.Error(() => $"sub-predicate is not a {typeof(T).Name}");
}
