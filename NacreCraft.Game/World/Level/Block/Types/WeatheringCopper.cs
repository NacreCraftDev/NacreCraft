using NacreCraft.Codec;
using NacreCraft.Registry.State;
using WeatherState = NacreCraft.Game.World.Level.Block.WeatheringCopperCollection.WeatherState;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//WeatheringCopper behavior contract, maps to vanilla net.minecraft.world.level.block.WeatheringCopper
//A weathering block advances through the four WeatherState values on random ticks; this interface carries the
//block progression mappings (unaffected -> exposed -> weathered -> oxidized) and the default age/chance behavior
public interface WeatheringCopper : ChangeOverTimeBlock<WeatherState>
{
    //GetNext the block this block weathers into, empty when it is oxidized or not part of a weathering family, maps to vanilla getNext(Block)
    static Optional<RegBlock> GetNext(RegBlock block) => WeatheringCopperMappings.GetNext(block);

    //GetPrevious the block this block weathered from, empty at the unaffected stage, maps to vanilla getPrevious(Block)
    static Optional<RegBlock> GetPrevious(RegBlock block) => WeatheringCopperMappings.GetPrevious(block);

    //GetFirst walks back to the unaffected block at the start of the weathering family, maps to vanilla getFirst(Block)
    static RegBlock GetFirst(RegBlock block) => WeatheringCopperMappings.GetFirst(block);

    //GetPrevious the state with the same properties copied onto the previous block, maps to vanilla getPrevious(BlockState)
    static Optional<BlockState> GetPrevious(BlockState state)
        => GetPrevious(state.Owner).Map(block => WeatheringCopperMappings.WithPropertiesOf(block, state));

    //GetFirst the state with the same properties copied onto the unaffected block, maps to vanilla getFirst(BlockState)
    static BlockState GetFirst(BlockState state)
        => WeatheringCopperMappings.WithPropertiesOf(GetFirst(state.Owner), state);

    //NextState copies the current state properties onto the next oxidized block, maps to vanilla WeatheringCopper.getNext(BlockState)
    static Optional<BlockState> NextState(BlockState state)
        => GetNext(state.Owner).Map(block => WeatheringCopperMappings.WithPropertiesOf(block, state));

    //ChanceModifierFor the oxidation chance multiplier; unaffected blocks weather at 0.75 while later stages use 1, maps to vanilla getChanceModifier
    static float ChanceModifierFor(WeatherState age)
        => age == WeatherState.Unaffected ? 0.75f : 1.0f;

    //StateFromName parses the weathering state from a registry name, covering both plain and waxed prefixes
    static WeatherState StateFromName(string name) => WeatheringCopperMappings.StateFromName(name);

    //WithPropertiesOf copies all matching property values from source onto target's default state
    static BlockState WithPropertiesOf(RegBlock target, BlockState source)
        => WeatheringCopperMappings.WithPropertiesOf(target, source);
}

//WeatheringCopperMappings holds the registry-name driven block progression table so the mapping is resolved lazily
//after the block registry has bootstrapped; the collection name tables mirror the copper families registered in vanilla Blocks.java
internal static class WeatheringCopperMappings
{
    //The fifteen copper block families in vanilla registration order; each collection carries weathering and waxed names
    private static readonly WeatheringCopperCollection<string>[] Families =
    {
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Same(
            new WeatheringCopperCollection.ByState<string>("copper_block", "copper", "copper", "copper"))),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("cut_copper")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("chiseled_copper")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("cut_copper_slab")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("cut_copper_stairs")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_door")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_trapdoor")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_bars")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_grate")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_bulb")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_lantern")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_chest")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_golem_statue")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("lightning_rod")),
        WeatheringCopperCollection.PrefixWithState(WeatheringCopperCollection.Create("copper_chain")),
    };

    //Three progressions per family: unaffected->exposed, exposed->weathered, weathered->oxidized
    private const int ExpectedProgressions = 15 * 3;

    //Name-based progression tables mirror the collection tables and resolve even for blocks not yet bound to registry instances
    private static readonly Dictionary<string, string> NextByName = BuildNameMap();
    private static readonly Dictionary<string, string> PreviousByName = InvertNameMap(NextByName);

    private static Dictionary<RegBlock, RegBlock>? _nextByBlock;
    private static Dictionary<RegBlock, RegBlock>? _previousByBlock;
    private static bool _mappingComplete;

    //GetNext looks up the next oxidation stage block, maps to vanilla NEXT_BY_BLOCK
    public static Optional<RegBlock> GetNext(RegBlock block)
    {
        if (block is null) return Optional<RegBlock>.Empty();
        if (NextByBlock().TryGetValue(block, out var next)) return Optional<RegBlock>.Of(next);
        if (NextByName.TryGetValue(block.Id.Path, out var nextName) && Blocks.TryGetBlock(nextName, out var nextBlock))
            return Optional<RegBlock>.Of(nextBlock);
        return Optional<RegBlock>.Empty();
    }

    //GetPrevious looks up the previous oxidation stage block, maps to vanilla PREVIOUS_BY_BLOCK
    public static Optional<RegBlock> GetPrevious(RegBlock block)
    {
        if (block is null) return Optional<RegBlock>.Empty();
        if (PreviousByBlock().TryGetValue(block, out var previous)) return Optional<RegBlock>.Of(previous);
        if (PreviousByName.TryGetValue(block.Id.Path, out var previousName)
            && Blocks.TryGetBlock(previousName, out var previousBlock))
            return Optional<RegBlock>.Of(previousBlock);
        return Optional<RegBlock>.Empty();
    }

    //GetFirst walks the inverse chain back to the unaffected block, maps to vanilla getFirst(Block)
    public static RegBlock GetFirst(RegBlock block)
    {
        var candidate = block;
        while (true)
        {
            var previous = GetPrevious(candidate);
            if (!previous.IsPresent) return candidate;
            var found = previous.Get();
            if (ReferenceEquals(found, candidate)) return candidate;
            candidate = found;
        }
    }

    //WithPropertiesOf copies all property values present on both blocks, maps to vanilla BlockState.withPropertiesOf
    public static BlockState WithPropertiesOf(RegBlock target, BlockState source)
    {
        var result = target.DefaultBlockState;
        foreach (var binding in source.GetValues())
        {
            if (!result.HasProperty(binding.Property)) continue;
            result = result.SetValue(binding.Property, binding.Value);
        }
        return result;
    }

    //StateFromName parses the oxidation stage from the registry name, stripping a leading waxed_ prefix first
    public static WeatherState StateFromName(string name)
    {
        var normalized = name.StartsWith("waxed_", StringComparison.Ordinal) ? name["waxed_".Length..] : name;
        if (normalized.StartsWith("exposed_", StringComparison.Ordinal)) return WeatherState.Exposed;
        if (normalized.StartsWith("weathered_", StringComparison.Ordinal)) return WeatherState.Weathered;
        if (normalized.StartsWith("oxidized_", StringComparison.Ordinal)) return WeatherState.Oxidized;
        return WeatherState.Unaffected;
    }

    //NextByBlock builds the forward progression map once every family block is registered
    private static Dictionary<RegBlock, RegBlock> NextByBlock()
    {
        if (_mappingComplete && _nextByBlock is not null) return _nextByBlock;
        var map = BuildNextMap();
        if (map.Count >= ExpectedProgressions)
        {
            _nextByBlock = map;
            _previousByBlock = Invert(map);
            _mappingComplete = true;
        }
        return map;
    }

    //PreviousByBlock builds the inverse progression map alongside the forward map
    private static Dictionary<RegBlock, RegBlock> PreviousByBlock()
    {
        if (_mappingComplete && _previousByBlock is not null) return _previousByBlock;
        var next = NextByBlock();
        if (_mappingComplete && _previousByBlock is not null) return _previousByBlock;
        return Invert(next);
    }

    private static Dictionary<RegBlock, RegBlock> BuildNextMap()
    {
        var map = new Dictionary<RegBlock, RegBlock>();
        foreach (var family in Families)
        {
            var weathering = family.Weathering;
            AddProgression(map, weathering.Unaffected, weathering.Exposed);
            AddProgression(map, weathering.Exposed, weathering.Weathered);
            AddProgression(map, weathering.Weathered, weathering.Oxidized);
        }
        return map;
    }

    private static void AddProgression(Dictionary<RegBlock, RegBlock> map, string fromName, string toName)
    {
        if (Blocks.TryGetBlock(fromName, out var fromBlock) && Blocks.TryGetBlock(toName, out var toBlock))
            map[fromBlock] = toBlock;
    }

    private static Dictionary<RegBlock, RegBlock> Invert(Dictionary<RegBlock, RegBlock> next)
    {
        var previous = new Dictionary<RegBlock, RegBlock>(next.Count);
        foreach (var (from, to) in next) previous[to] = from;
        return previous;
    }

    private static Dictionary<string, string> BuildNameMap()
    {
        var map = new Dictionary<string, string>(ExpectedProgressions, StringComparer.Ordinal);
        foreach (var family in Families)
        {
            var weathering = family.Weathering;
            map[weathering.Unaffected] = weathering.Exposed;
            map[weathering.Exposed] = weathering.Weathered;
            map[weathering.Weathered] = weathering.Oxidized;
        }
        return map;
    }

    private static Dictionary<string, string> InvertNameMap(Dictionary<string, string> next)
    {
        var previous = new Dictionary<string, string>(next.Count, StringComparer.Ordinal);
        foreach (var (from, to) in next) previous[to] = from;
        return previous;
    }
}
