using NacreCraft.Registry.State;

namespace NacreCraft.Registry;

//PoiType point of interest type, maps to vanilla net.minecraft.world.entity.ai.village.poi.PoiType
public sealed class PoiType
{
    public static readonly Predicate<Holder<PoiType>> None = static _ => false;

    public Identifier Id { get; }

    public IReadOnlySet<BlockState> MatchingStates { get; }

    public int MaxTickets { get; }

    public int ValidRange { get; }

    public PoiType(Identifier id, IEnumerable<BlockState> matchingStates, int maxTickets, int validRange)
    {
        Id = id;
        MatchingStates = new HashSet<BlockState>(matchingStates);
        MaxTickets = maxTickets;
        ValidRange = validRange;
    }

    public bool Is(BlockState state) => MatchingStates.Contains(state);

    public override string ToString() => Id.ToString();
}
