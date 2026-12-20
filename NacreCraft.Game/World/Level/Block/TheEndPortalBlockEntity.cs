using NacreCraft.Primitives;
using NacreCraft.Registry.State;

namespace NacreCraft.Game.World.Level.Block;

//TheEndPortalBlockEntity base block entity of the end portal and end gateway, maps to vanilla net.minecraft.world.level.block.entity.TheEndPortalBlockEntity
public class TheEndPortalBlockEntity : BlockEntity
{
    protected TheEndPortalBlockEntity(BlockEntityType type, BlockPos pos) : base(type, pos) { }

    public TheEndPortalBlockEntity(BlockPos pos) : this(BlockEntityTypes.END_PORTAL, pos) { }

    public TheEndPortalBlockEntity(BlockPos pos, BlockState state) : this(pos) { }

    //ShouldRenderFace end portal and gateway faces render only along the vertical axis, maps to vanilla shouldRenderFace
    public virtual bool ShouldRenderFace(Direction direction) => direction.AxisValue == Direction.Axis.Y;
}
