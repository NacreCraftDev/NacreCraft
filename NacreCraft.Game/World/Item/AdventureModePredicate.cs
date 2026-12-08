using NacreCraft.Codec;
using NacreCraft.Game.Advancements.Predicates;

namespace NacreCraft.Game.World.Items;

//AdventureModePredicate the can_break/can_place block list of an adventure item, maps to vanilla net.minecraft.world.item.AdventureModePredicate
//NC has no BlockInWorld predicate test yet, so this class carries the parsed predicates and their codec
public sealed class AdventureModePredicate(IReadOnlyList<BlockPredicate> predicates)
{
    public static readonly AdventureModePredicate Empty = new(Array.Empty<BlockPredicate>());

    public static readonly Codec<AdventureModePredicate> Codec =
        BlockPredicate.Codec.ListOf().Xmap(list => new AdventureModePredicate(list), value => value.Predicates);

    public IReadOnlyList<BlockPredicate> Predicates { get; } = predicates;

    public bool IsEmpty => Predicates.Count == 0;
}
