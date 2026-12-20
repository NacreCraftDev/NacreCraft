using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//SnowyBlock snowy overlay state base, maps to vanilla net.minecraft.world.level.block.SnowyBlock
//Tracks whether a snow block sits above; mycelium and grass extend it through SpreadingSnowyBlock
public class SnowyBlock : BlockBehaviour
{
    public static readonly BooleanProperty Snowy = new("snowy");

    protected static readonly TagKey<RegBlock> SnowTag =
        TagKey<RegBlock>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace("snow"));

    private readonly string _name;

    public SnowyBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["snowy"] = Snowy,
    };

    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState();
        if (state.HasProperty(Snowy)) state = state.SetValue(Snowy, false);
        return state;
    }

    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Up && state.HasProperty(Snowy))
            return state.SetValue(Snowy, IsSnowySetting(neighbourState));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var above = level.GetBlockState(pos.Offset(Direction.Up));
        var state = DefaultBlockState;
        if (state.HasProperty(Snowy))
            state = state.SetValue(Snowy, above is { } aboveState && IsSnowySetting(aboveState));
        return state;
    }

    //IsSnowySetting whether the block above counts as snow, maps to vanilla SnowyBlock.isSnowySetting
    protected static bool IsSnowySetting(BlockState aboveState)
    {
        if (aboveState.Is(SnowTag)) return true;
        //Fallback for unbound tags, the vanilla snow tag holds exactly these blocks
        return aboveState.Owner.Id.Path is "snow" or "snow_block" or "powder_snow";
    }
}
