using NacreCraft.Codec;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//PassengerPredicate passenger predicate, maps to vanilla net.minecraft.advancements.predicates.entity.PassengerPredicate
//Matches when at least one direct passenger satisfies the nested entity predicate
public sealed record PassengerPredicate(EntityPredicate Passenger) : EntitySubPredicate
{
    public static readonly Codec<PassengerPredicate> Codec = EntityPredicate.Codec.ComapFlatMap(
        predicate => DataResult<PassengerPredicate>.Success(new PassengerPredicate(predicate)),
        predicate => predicate.Passenger);

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
        => entity.Passengers.Any(passenger => Passenger.Matches(level, position, passenger));
}
