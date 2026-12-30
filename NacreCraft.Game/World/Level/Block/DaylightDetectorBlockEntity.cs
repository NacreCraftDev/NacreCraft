using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block;

//DaylightDetectorBlockEntity daylight detector block entity, maps to vanilla net.minecraft.world.level.block.entity.DaylightDetectorBlockEntity
//The block updates its redstone power every twenty game ticks through the block entity ticker
public sealed class DaylightDetectorBlockEntity : BlockEntity
{
    private const int RefreshPeriod = 20;

    public DaylightDetectorBlockEntity(BlockPos pos) : base(BlockEntityTypes.DAYLIGHT_DETECTOR, pos) { }

    public override void Tick()
    {
        if (Level is not ServerLevel level) return;
        if (level.GameTime % RefreshPeriod != 0) return;
        if (level.GetBlockState(Pos) is { } state && state.Owner is Blocks.DaylightDetectorBlock)
            Blocks.DaylightDetectorBlock.UpdateSignalStrength(level, Pos, state);
    }
}
