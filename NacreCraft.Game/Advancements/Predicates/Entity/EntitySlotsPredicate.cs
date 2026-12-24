using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//EntitySlotsPredicate entity slots predicate, maps to vanilla net.minecraft.advancements.predicates.entity.EntitySlotsPredicate
//Matches the slot ranges against the entity when the entity exposes a SlotProvider
public sealed record EntitySlotsPredicate(SlotsPredicate Slots) : EntitySubPredicate
{
    public static readonly Codec<EntitySlotsPredicate> Codec = SlotsPredicate.Codec.ComapFlatMap(
        slots => DataResult<EntitySlotsPredicate>.Success(new EntitySlotsPredicate(slots)),
        predicate => predicate.Slots);

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
        => entity is SlotProvider provider && Slots.Matches(provider);
}
