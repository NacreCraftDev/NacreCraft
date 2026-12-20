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

//DirectionalBlock block type, maps to vanilla net.minecraft.world.level.block.DirectionalBlock
//FACING is the six-direction facing; placement faces opposite the player's nearest looking direction
public class DirectionalBlock : BlockBehaviour
{
    //FacingProperty six-direction facing, maps to vanilla DirectionalBlock.FACING (BlockStateProperties.FACING)
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.FacingProperty;

    private readonly string _name;

    public DirectionalBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
    };

    //GetStateForPlacement the facing is opposite the player's nearest looking direction, maps to the generic directional placement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => DefaultBlockState.SetValue(FacingProperty, lookingDirection.Opposite.ToState());

    //GetStateForPlacement the four-argument version has no looking direction, so the horizontal facing stands in for it
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing);

    //Rotate turns the facing with the structure rotation, maps to vanilla Block.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla Block.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));
}
