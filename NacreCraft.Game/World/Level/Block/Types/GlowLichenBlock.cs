using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//GlowLichenBlock, maps to vanilla net.minecraft.world.level.block.GlowLichenBlock
//A waterloggable multiface block that spreads across surfaces over bone meal and emits light seven while any face is set
public class GlowLichenBlock : MultifaceSpreadeableBlock, SimpleWaterloggedBlock, BonemealableBlock
{
    //LightLevel the block light emitted while at least one face is occupied, maps to vanilla emission(7)
    public const int LightLevel = 7;

    private readonly string _name;
    private readonly MultifaceSpreader _spreader;

    public GlowLichenBlock(string name)
    {
        _name = name;
        _spreader = new MultifaceSpreader(new GlowLichenSpreadConfig(this));
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow down|east|north|south|up|waterlogged|west in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["down"] = BlockStateProperties.FaceDown,
        ["east"] = BlockStateProperties.FaceEast,
        ["north"] = BlockStateProperties.FaceNorth,
        ["south"] = BlockStateProperties.FaceSouth,
        ["up"] = BlockStateProperties.FaceUp,
        ["waterlogged"] = Waterlogged,
        ["west"] = BlockStateProperties.FaceWest,
    };

    //Default state has no faces set and is dry, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
    {
        var state = base.CreateDefaultState();
        foreach (var face in Direction.Values) state = state.SetValue(GetFaceProperty(face), false);
        return state.SetValue(Waterlogged, false);
    }

    //Glow lichen is replaceable, has no collision and does not occlude light, maps to vanilla Properties
    public override bool CanBeReplaced => true;

    public override bool HasCollision => false;

    public override bool CanOcclude => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetLightEmission emits light only while at least one face is present, maps to vanilla GlowLichenBlock.emission
    public override int GetLightEmission(BlockState state) => HasAnyFace(state) ? LightLevel : 0;

    //Emission light emission helper matching vanilla GlowLichenBlock.emission(int)
    public static int Emission(BlockState state, int lightEmission) => HasAnyFace(state) ? lightEmission : 0;

    //PropagatesSkylightDown skylight passes while the cell has no fluid, maps to vanilla propagatesSkylightDown
    public override bool PropagatesSkylightDown(BlockState state) => state.FluidState.IsEmpty;

    //Spreader the spreader used by bone meal and automatic spread, maps to vanilla getSpreader
    public override MultifaceSpreader Spreader => _spreader;

    //GetFluidState a waterlogged cell holds a water source without the falling flag, maps to vanilla getFluidState
    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(Waterlogged) ? Fluids.Water.GetSourceState(false) : FluidState.Empty;

    //UpdateShape schedules the water tick while waterlogged and drops faces whose neighbor can no longer hold them
    //maps to vanilla MultifaceBlock.updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (state.GetValue(Waterlogged))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (!HasAnyFace(state)) return Blocks.AIR.DefaultBlockState;
        if (!HasFace(state, directionToNeighbour)
            || CanAttachToBoth(directionToNeighbour, neighbourPos, neighbourState))
            return state;
        return RemoveFace(state, GetFaceProperty(directionToNeighbour));
    }

    //CanSurvive every occupied face must still have a supporting neighbor, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var hasAtLeastOneFace = false;
        foreach (var direction in Direction.Values)
        {
            if (!HasFace(state, direction)) continue;
            if (!CanAttachToBoth(level, pos, direction)) return false;
            hasAtLeastOneFace = true;
        }
        return hasAtLeastOneFace;
    }

    //GetStateForPlacement adds the new face and waterlogs a fresh glow lichen placed into a water source
    //maps to vanilla MultifaceBlock.getStateForPlacement
    public override BlockState? GetStateForPlacement(BlockState oldState, ISculkBlockAccess level,
        BlockPos placementPos, Direction placementDirection)
    {
        if (!IsValidPlacement(oldState, level, placementPos, placementDirection)) return null;
        BlockState newState;
        if (ReferenceEquals(oldState.Owner, this))
            newState = oldState;
        else if (oldState.FluidState.IsSourceOfType(Fluids.Water))
            newState = DefaultBlockState.SetValue(Waterlogged, true);
        else
            newState = DefaultBlockState;
        return newState.SetValue(GetFaceProperty(placementDirection), true);
    }

    //IsValidPlacement whether the face may be added to the cell from that side, maps to vanilla isValidStateForPlacement
    private bool IsValidPlacement(BlockState oldState, ISculkBlockAccess level, BlockPos placementPos,
        Direction placementDirection)
    {
        if (!IsFaceSupported(placementDirection)) return false;
        if (ReferenceEquals(oldState.Owner, this) && HasFace(oldState, placementDirection)) return false;
        return CanAttachToBoth(level, placementPos, placementDirection);
    }

    //RemoveFace clears one face and turns the cell to air when no face is left, maps to vanilla removeFace
    private static BlockState RemoveFace(BlockState state, BooleanProperty property)
    {
        var newState = state.SetValue(property, false);
        return HasAnyFace(newState) ? newState : Blocks.AIR.DefaultBlockState;
    }

    //CanAttachToBoth whether the neighbor on that side has a full face, checking both support and collision shapes
    //maps to vanilla MultifaceBlock.canAttachTo
    private static bool CanAttachToBoth(ISculkBlockAccess level, BlockPos pos, Direction towardsNeighbour)
    {
        var neighbourPos = pos.Offset(towardsNeighbour);
        if (level.GetBlockState(neighbourPos) is not { } neighbourState) return false;
        return CanAttachToBoth(towardsNeighbour, neighbourPos, neighbourState);
    }

    private static bool CanAttachToBoth(IBlockReader level, BlockPos pos, Direction towardsNeighbour)
    {
        var neighbourPos = pos.Offset(towardsNeighbour);
        if (level.GetBlockState(neighbourPos) is not { } neighbourState) return false;
        return CanAttachToBoth(towardsNeighbour, neighbourPos, neighbourState);
    }

    private static bool CanAttachToBoth(Direction towardsNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (neighbourState.Owner is not BlockBehaviour behaviour) return false;
        var faceDirection = towardsNeighbour.Opposite;
        return NacreCraft.Registry.Block.IsFaceFull(
                   behaviour.GetBlockSupportShape(neighbourState, EmptyBlockGetter.Instance, neighbourPos),
                   faceDirection)
               || NacreCraft.Registry.Block.IsFaceFull(
                   behaviour.GetCollisionShape(neighbourState, EmptyBlockGetter.Instance, neighbourPos,
                       CollisionContext.Empty),
                   faceDirection);
    }

    //IsValidBonemealTarget bone meal works when the spreader can place at least one face from any side, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
    {
        var access = new ServerLevelSculkAccess(level);
        foreach (var face in Direction.Values)
        {
            if (_spreader.CanSpreadInAnyDirection(state, access, pos, face.Opposite)) return true;
        }
        return false;
    }

    //IsBonemealSuccess bone meal always succeeds when the target is valid, maps to vanilla isBonemealSuccess
    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal spreads one face from a random occupied face toward a random direction, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
        => _spreader.SpreadFromRandomFaceTowardRandomDirection(state, new ServerLevelSculkAccess(level), pos,
            random);

    //Rotate turns all occupied faces with a structure rotation, maps to vanilla MultifaceBlock.rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        var result = state;
        foreach (var direction in Direction.Values)
        {
            var target = StructureTransforms.Rotate(rotation, direction);
            result = result.SetValue(GetFaceProperty(target), HasFace(state, direction));
        }
        return result;
    }

    //Mirror flips all occupied faces with a structure mirror, maps to vanilla MultifaceBlock.mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        var result = state;
        foreach (var direction in Direction.Values)
        {
            var target = StructureTransforms.MirrorDirection(mirror, direction);
            result = result.SetValue(GetFaceProperty(target), HasFace(state, direction));
        }
        return result;
    }

    //GlowLichenSpreadConfig the glow lichen spreader rules: plain air/same block/water source replacement plus the
    //support-or-collision face check, maps to vanilla MultifaceSpreader.DefaultSpreaderConfig
    private sealed class GlowLichenSpreadConfig : SpreadConfig
    {
        private readonly GlowLichenBlock _block;

        public GlowLichenSpreadConfig(GlowLichenBlock block) => _block = block;

        public BlockState? GetStateForPlacement(BlockState oldState, ISculkBlockAccess level,
            BlockPos placementPos, Direction placementDirection)
            => _block.GetStateForPlacement(oldState, level, placementPos, placementDirection);

        public bool CanSpreadInto(ISculkBlockAccess level, BlockPos sourcePos, SpreadPos spreadPos)
        {
            if (level.GetBlockState(spreadPos.Pos) is not { } existingState) return false;
            var replaceable = existingState.Owner.IsAir
                || ReferenceEquals(existingState.Owner, _block)
                || (ReferenceEquals(existingState.Owner, Blocks.WATER) && existingState.FluidState.IsSource);
            return replaceable
                && _block.IsValidPlacement(existingState, level, spreadPos.Pos, spreadPos.Face);
        }
    }
}
