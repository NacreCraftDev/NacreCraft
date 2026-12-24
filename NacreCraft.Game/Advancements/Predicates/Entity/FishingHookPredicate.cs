using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//FishingHookPredicate fishing hook predicate, maps to vanilla net.minecraft.advancements.predicates.entity.FishingHookPredicate
//An absent requirement matches anything; otherwise the entity must be a fishing hook whose open-water state equals the requirement
public sealed record FishingHookPredicate(Optional<bool> InOpenWater) : EntitySubPredicate
{
    public static readonly FishingHookPredicate Any = new(Optional<bool>.Empty());

    public static readonly Codec<FishingHookPredicate> Codec =
        RecordCodecBuilder.Of1<FishingHookPredicate, Optional<bool>>(
            Codecs.Bool.OptionalFieldOf("in_open_water")
                .ForGetter<FishingHookPredicate, Optional<bool>>(predicate => predicate.InOpenWater),
            inOpenWater => new FishingHookPredicate(inOpenWater));

    public static FishingHookPredicate InOpenWaterOf(bool requirement) => new(Optional<bool>.Of(requirement));

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
        => !InOpenWater.IsPresent
           || entity is FishingHook hook && InOpenWater.Get() == hook.IsOpenWaterFishing();
}
