using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//TargetedEntityPredicate targeted entity predicate, maps to vanilla net.minecraft.advancements.predicates.entity.TargetedEntityPredicate
//Matches the current attack target of a mob against the nested entity predicate
public sealed record TargetedEntityPredicate(EntityPredicate Target) : EntitySubPredicate
{
    public static readonly Codec<TargetedEntityPredicate> Codec = EntityPredicate.Codec.ComapFlatMap(
        predicate => DataResult<TargetedEntityPredicate>.Success(new TargetedEntityPredicate(predicate)),
        predicate => predicate.Target);

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
        => Target.Matches(level, position, entity is Mob mob ? mob.GetTarget() : null);
}
