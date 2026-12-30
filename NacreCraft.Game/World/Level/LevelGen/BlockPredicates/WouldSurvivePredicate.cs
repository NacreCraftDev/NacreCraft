using NacreCraft.Codec;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.LevelGen.BlockPredicates;

//WouldSurvivePredicate whether the block can survive here, maps to vanilla WouldSurvivePredicate
public class WouldSurvivePredicate : BlockPredicate
{
    public static readonly Codec<WouldSurvivePredicate> Codec =
        RecordCodecBuilder.Of2<WouldSurvivePredicate, Vec3i, BlockState>(
            Vec3iCodec.Offset16.OptionalFieldOf("offset", Vec3i.Zero)
                .ForGetter<WouldSurvivePredicate, Vec3i>(p => p._offset),
            BlockStateCodec.Instance.FieldOf("state")
                .ForGetter<WouldSurvivePredicate, BlockState>(p => p._state),
            (offset, state) => new WouldSurvivePredicate(offset, state));

    private readonly Vec3i _offset;
    private readonly BlockState _state;

    public WouldSurvivePredicate(Vec3i offset, BlockState state)
    {
        _offset = offset;
        _state = state;
    }

    public Vec3i Offset => _offset;

    public BlockState State => _state;

    //Test whether the state can survive at origin offset by offset, maps to vanilla test
    public override bool Test(WorldGenRegion level, BlockPos origin)
    {
        var pos = origin.Offset(_offset);
        return _state.Owner is BlockBehaviour behaviour && behaviour.CanSurvive(level, pos, _state);
    }

    public override BlockPredicateType Type => BlockPredicateType.WouldSurvive;
}
