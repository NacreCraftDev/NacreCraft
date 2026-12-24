using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.Advancements.Predicates;

//SlotsPredicate slot contents predicate, maps to vanilla net.minecraft.advancements.predicates.SlotsPredicate
//Each named slot range must contain at least one stack matching its item predicate
//Matches either a menu directly or an entity SlotProvider such as a player or living entity
public sealed record SlotsPredicate(IReadOnlyDictionary<SlotRange, ItemPredicate> Slots)
{
    //Codec slot range to item predicate map, maps to vanilla CODEC
    public static readonly Codec<SlotsPredicate> Codec =
        Codecs.UnboundedMap(SlotRanges.Codec, ItemPredicate.Codec).ComapFlatMap(
            map => DataResult<SlotsPredicate>.Success(new SlotsPredicate(map)),
            predicate => predicate.Slots.ToDictionary(entry => entry.Key, entry => entry.Value));

    //Matches every range must contain a matching stack on the entity's slot provider, maps to vanilla matches(SlotProvider)
    public bool Matches(SlotProvider provider)
        => MatchesCore(slotId => provider.GetSlot(slotId)?.Get());

    //Matches every range must contain a matching stack in the menu, maps to vanilla matches on a menu-backed provider
    public bool Matches(AbstractContainerMenu menu)
        => MatchesCore(slotId => menu.IsValidSlotIndex(slotId) ? menu.GetSlot(slotId).GetItem() : null);

    //MatchesCore succeeds when every range has at least one accessible slot whose stack satisfies the predicate
    private bool MatchesCore(Func<int, ItemStack?> slotGetter)
    {
        foreach (var entry in Slots)
        {
            var matched = false;
            foreach (var slotId in entry.Key.Slots)
            {
                if (slotGetter(slotId) is not { } stack || !entry.Value.Test(stack)) continue;
                matched = true;
                break;
            }
            if (!matched) return false;
        }
        return true;
    }
}
