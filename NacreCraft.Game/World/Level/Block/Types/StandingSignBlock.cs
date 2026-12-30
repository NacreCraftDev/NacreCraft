using NacreCraft.Codec;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//StandingSignBlock a sign standing on the block below, maps to vanilla net.minecraft.world.level.block.StandingSignBlock
//Rotation is a sixteen-way segment value; placement faces the player and water in the cell makes it waterlogged
public class StandingSignBlock : SignBlock, PlainSignBlock
{
    //CODEC block definition codec, maps to vanilla StandingSignBlock.CODEC
    //Fields follow vanilla order: wood_type then properties
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<StandingSignBlock, WoodType, BlockPropertiesUnit>(
            BlockCodecs.WoodTypeCodec.FieldOf("wood_type")
                .ForGetter<StandingSignBlock, WoodType>(block => block.Type()),
            BlockCodecs.PropertiesField<StandingSignBlock>(),
            (woodType, _) => new StandingSignBlock(woodType.Name + "_sign", woodType)));

    //RotationProperty sixteen-way rotation, maps to vanilla StandingSignBlock.ROTATION
    public static readonly IntegerProperty RotationProperty = SignBlock.Rotation16;
    public static readonly BooleanProperty WaterloggedProperty = SignBlock.WaterloggedProperty;

    public StandingSignBlock(string name) : base(name) { }

    public StandingSignBlock(string name, WoodType type) : base(name, type) { }

    //Properties states follow rotation|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["rotation"] = RotationProperty,
        ["waterlogged"] = WaterloggedProperty,
    };

    //Default state faces rotation 8 without water, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(RotationProperty, 8)
            .SetValue(WaterloggedProperty, false);

    //CanSurvive the block below must be solid, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowPos = pos.Offset(Direction.Down);
        return level.GetBlockState(belowPos) is { } below && BlockSupport.IsSolid(level, belowPos, below);
    }

    //GetStateForPlacement faces opposite the player's rotation and picks up replaced water, maps to vanilla getStateForPlacement
    private BlockState GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing)
    {
        var water = level.GetFluidState(pos).Is(Fluids.Water);
        var yaw = horizontalFacing.IsHorizontal ? Direction.GetYRot(horizontalFacing) : 0.0f;
        var rotation = RotationSegment.ConvertToSegment(yaw + 180.0f);
        return DefaultBlockState
            .SetValue(RotationProperty, rotation)
            .SetValue(WaterloggedProperty, water);
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing) => GetPlacementState(level, pos, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection) => GetPlacementState(level, pos, horizontalFacing);

    //UpdateShape drops when the block below is no longer solid, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Down && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //GetYRotationDegrees rotation in degrees, maps to vanilla getYRotationDegrees
    public override float GetYRotationDegrees(BlockState state)
        => RotationSegment.ConvertToDegrees(state.GetValue(RotationProperty));

    //Rotate turns the sixteen-way rotation, maps to vanilla rotate
    public override BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(RotationProperty,
            StructureTransforms.RotateSteps(rotation, state.GetValue(RotationProperty), 16));

    //Mirror mirrors the sixteen-way rotation, maps to vanilla mirror
    public override BlockState Mirror(BlockState state, StructureMirror mirror)
        => state.SetValue(RotationProperty,
            StructureTransforms.MirrorSteps(mirror, state.GetValue(RotationProperty), 16));

    public PlainSignBlock.Attachment AttachmentPoint(BlockState state) => PlainSignBlock.Attachment.ground;
}
