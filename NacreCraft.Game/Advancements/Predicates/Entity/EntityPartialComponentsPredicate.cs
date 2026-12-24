using NacreCraft.Codec;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//EntityPartialComponentsPredicate partial entity components predicate, maps to vanilla net.minecraft.advancements.predicates.entity.EntityPartialComponentsPredicate
public sealed record EntityPartialComponentsPredicate(
    IReadOnlyDictionary<DataComponentPredicate.Type, DataComponentPredicate> Predicates) : EntitySubPredicate
{
    public static readonly Codec<EntityPartialComponentsPredicate> Codec =
        DataComponentPredicate.CODEC.ComapFlatMap(
            predicates => DataResult<EntityPartialComponentsPredicate>.Success(
                new EntityPartialComponentsPredicate(predicates)),
            value => value.Predicates.ToDictionary(entry => entry.Key, entry => entry.Value));

    public bool Matches(NacreCraft.Registry.Entity entity, ILevelReader? level, Vec3? position)
    {
        var components = new EntityComponentView(entity);
        foreach (var (type, predicate) in Predicates)
            if (!type.Matches(components, predicate)) return false;
        return true;
    }
}
