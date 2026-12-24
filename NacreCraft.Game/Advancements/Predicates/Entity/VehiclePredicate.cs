using NacreCraft.Codec;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//VehiclePredicate the entity must be riding a vehicle that satisfies the nested predicate, maps to vanilla
//net.minecraft.advancements.predicates.entity.VehiclePredicate
//The predicate body is the nested EntityPredicate directly, matching vanilla CODEC
public sealed record VehiclePredicate(EntityPredicate Vehicle) : EntitySubPredicate
{
    //Codec persistence codec, the nested entity predicate is the payload directly, maps to vanilla CODEC
    public static readonly Codec<VehiclePredicate> Codec = EntityPredicate.Codec.ComapFlatMap(
        vehicle => DataResult<VehiclePredicate>.Success(new VehiclePredicate(vehicle)),
        predicate => predicate.Vehicle);

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
        => Vehicle.Matches(level, position, entity.Vehicle);
}
