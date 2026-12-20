using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//HorizontalDirectionalBlock block type, maps to vanilla net.minecraft.world.level.block.HorizontalDirectionalBlock
//FACING is one of the four horizontal directions; placement faces opposite the player's horizontal facing
public class HorizontalDirectionalBlock : BlockBehaviour
{
    //FacingProperty horizontal facing, maps to vanilla HorizontalDirectionalBlock.FACING (BlockStateProperties.HORIZONTAL_FACING)
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    private readonly string _name;

    public HorizontalDirectionalBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
    };

    //GetStateForPlacement the facing is opposite the player's horizontal facing, maps to the generic horizontal placement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(FacingProperty, horizontalFacing.Opposite.ToState());

    //Rotate turns the facing with the structure rotation, maps to vanilla HorizontalDirectionalBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla HorizontalDirectionalBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
