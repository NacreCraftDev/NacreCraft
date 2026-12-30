using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StateTilt = NacreCraft.Registry.Enums.Tilt;

namespace NacreCraft.Game.World.Level.Block;

//BigDripleafBlock big dripleaf leaf, maps to vanilla net.minecraft.world.level.block.BigDripleafBlock
//An entity standing on the leaf tilts it through unstable, partial and full stages until it collapses, then resets after a delay
//The leaf can be waterlogged, grows a stem and leaf on bone meal, and reacts to redstone by resetting its tilt
public class BigDripleafBlock : BlockBehaviour, SimpleWaterloggedBlock, BonemealableBlock
{
    //WATERLOGGED whether the leaf cell holds water, maps to vanilla WATERLOGGED
    public static readonly BooleanProperty WATERLOGGED = BlockStateProperties.Waterlogged;

    //TILT leaf tilt stage, maps to vanilla TILT
    public static readonly EnumProperty<StateTilt> TILT = new("tilt", new[]
    {
        StateTilt.none, StateTilt.unstable, StateTilt.partial, StateTilt.full,
    });

    //FACING horizontal facing, maps to vanilla HorizontalDirectionalBlock.FACING
    public static readonly EnumProperty<StateDirection> FACING = BlockStateProperties.HorizontalFacing;

    //Tick delay from a tilt stage to the next, maps to vanilla DELAY_UNTIL_NEXT_TILT_STATE
    private const int UnstableDelay = 10;
    private const int PartialDelay = 10;
    private const int FullDelay = 100;

    //Sound events for tilt stages, maps to vanilla BIG_DRIPLEAF_TILT_DOWN/UP
    private static readonly SoundEvent TiltDownSound =
        new(Identifier.WithDefaultNamespace("block.big_dripleaf.tilt_down"));
    private static readonly SoundEvent TiltUpSound =
        new(Identifier.WithDefaultNamespace("block.big_dripleaf.tilt_up"));

    //Leaf collision shape per tilt stage, maps to vanilla SHAPE_LEAF
    private static readonly Dictionary<StateTilt, VoxelShape> ShapeLeaf = new()
    {
        [StateTilt.none] = NacreCraft.Registry.Block.Column(16.0, 11.0, 15.0),
        [StateTilt.unstable] = NacreCraft.Registry.Block.Column(16.0, 11.0, 15.0),
        [StateTilt.partial] = NacreCraft.Registry.Block.Column(16.0, 11.0, 13.0),
        [StateTilt.full] = NacreCraft.Primitives.Phys.Shapes.Empty(),
    };

    //Stem connection shape per horizontal facing, maps to the stems map in vanilla makeShapes
    private static readonly Dictionary<Direction, VoxelShape> StemShapes =
        NacreCraft.Primitives.Phys.Shapes.RotateHorizontal(
            NacreCraft.Registry.Block.Column(6.0, 0.0, 13.0).Move(0.0, 0.0, 0.25).Optimize());

    //Combined visual shape for each tilt/facing pair, maps to vanilla this.shapes
    private static readonly Dictionary<(StateTilt, Direction), VoxelShape> FullShapes = BuildFullShapes();

    private readonly string _name;

    public BigDripleafBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing|tilt|waterlogged in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FACING,
        ["tilt"] = TILT,
        ["waterlogged"] = WATERLOGGED,
    };

    //Vanilla big dripleaf default state is FACING=north TILT=none WATERLOGGED=false
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0]
            .SetValue(FACING, StateDirection.north)
            .SetValue(TILT, StateTilt.none)
            .SetValue(WATERLOGGED, false);

    //Vanilla big dripleaf hardness 0.1
    public override float DestroySpeed => 0.1f;

    private static Dictionary<(StateTilt, Direction), VoxelShape> BuildFullShapes()
    {
        var shapes = new Dictionary<(StateTilt, Direction), VoxelShape>();
        foreach (var tilt in new[] { StateTilt.none, StateTilt.unstable, StateTilt.partial, StateTilt.full })
        foreach (var facing in new[] { Direction.North, Direction.East, Direction.South, Direction.West })
        {
            var leaf = ShapeLeaf[tilt];
            var stem = StemShapes[facing];
            shapes[(tilt, facing)] = tilt == StateTilt.full
                ? stem
                : NacreCraft.Primitives.Phys.Shapes.Or(leaf, stem);
        }
        return shapes;
    }

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => FullShapes[(state.GetValue(TILT), state.GetValue(FACING).ToPrimitive())];

    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context)
        => ShapeLeaf[state.GetValue(TILT)];

    //PlaceWithRandomHeight generates a stem column of random height 2-5 topped with a leaf, maps to vanilla placeWithRandomHeight
    public static void PlaceWithRandomHeight(ServerLevel level, RandomSource random, BlockPos stemBottomPos,
        Direction facing)
    {
        var desiredHeight = random.NextInt(2, 6);
        var pos = stemBottomPos;
        var height = 0;
        while (height < desiredHeight && CanPlaceAt(level, pos))
        {
            height++;
            pos = pos.Offset(Direction.Up);
        }
        var leafY = stemBottomPos.Y + height - 1;
        pos = stemBottomPos;
        while (pos.Y < leafY)
        {
            BigDripleafStemBlock.Place(level, pos, level.GetFluidState(pos), facing);
            pos = pos.Offset(Direction.Up);
        }
        Place(level, pos, level.GetFluidState(pos), facing);
    }

    //CanReplace whether the cell can be overwritten by a dripleaf, maps to vanilla canReplace
    private static bool CanReplace(BlockState? state)
        => state is { } s && (s.IsAir || s.Owner.Id.Path is "water" or "small_dripleaf");

    //CanPlaceAt whether a dripleaf can grow into the cell, maps to vanilla canPlaceAt
    public static bool CanPlaceAt(ServerLevel level, BlockPos pos)
        => CanGrowInto(level, pos);

    //CanGrowInto whether the cell is inside build height and replaceable, maps to vanilla canGrowInto
    public static bool CanGrowInto(ServerLevel level, BlockPos pos)
        => pos.Y >= level.MinBuildHeight && pos.Y < level.MaxBuildHeight && CanReplace(level.GetBlockState(pos));

    //Place writes a big dripleaf leaf with its waterlogged state and facing, maps to vanilla place
    public static bool Place(ServerLevel level, BlockPos pos, FluidState fluidState, Direction facing)
    {
        var newState = Blocks.GetState("big_dripleaf")
            .SetValue(WATERLOGGED, fluidState.IsSourceOfType(Fluids.Water))
            .SetValue(FACING, facing.ToState());
        return level.SetBlock(pos, newState, BlockUpdateFlags.All);
    }

    //OnProjectileHit collapses the leaf fully when a projectile hits it, maps to vanilla onProjectileHit
    public override void OnProjectileHit(ServerLevel level, BlockState state, BlockHitResult hit,
        Projectile projectile)
        => SetTiltAndScheduleTick(state, level, hit.BlockPos, StateTilt.full, TiltDownSound);

    public override FluidState GetFluidState(BlockState state)
        => state.GetValue(WATERLOGGED) ? Fluids.Water.GetSourceState(false) : base.GetFluidState(state);

    //CanSurvive a leaf rests on another leaf, a stem or a supports_big_dripleaf block, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var below = level.GetBlockState(pos.Offset(Direction.Down));
        return below is { } b
               && (ReferenceEquals(b.Owner, this)
                   || b.Owner.Id.Path == "big_dripleaf_stem"
                   || b.Is(BlockTags.SupportsBigDripleaf));
    }

    //UpdateShape drops without support, turns into a stem when another leaf grows above, and schedules the water tick
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Down && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        if (state.GetValue(WATERLOGGED))
            level.ScheduleTick(pos, Fluids.Water, Fluids.Water.GetTickDelay(level));
        if (directionToNeighbour == Direction.Up && ReferenceEquals(neighbourState.Owner, this))
            return Blocks.GetState("big_dripleaf_stem")
                .SetValue(FACING, state.GetValue(FACING))
                .SetValue(BigDripleafStemBlock.WATERLOGGED, state.GetValue(WATERLOGGED));
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //IsValidBonemealTarget bone meal works when the cell above can grow, maps to vanilla isValidBonemealTarget
    public bool IsValidBonemealTarget(ServerLevel level, BlockPos pos, BlockState state)
        => CanGrowInto(level, pos.Offset(Direction.Up));

    public bool IsBonemealSuccess(ServerLevel level, RandomSource random, BlockPos pos, BlockState state) => true;

    //PerformBonemeal turns the leaf into a stem and grows a fresh leaf above, maps to vanilla performBonemeal
    public void PerformBonemeal(ServerLevel level, RandomSource random, BlockPos pos, BlockState state)
    {
        var abovePos = pos.Offset(Direction.Up);
        if (!CanPlaceAt(level, abovePos)) return;
        var facing = state.GetValue(FACING).ToPrimitive();
        BigDripleafStemBlock.Place(level, pos, state.FluidState, facing);
        Place(level, abovePos, level.GetFluidState(abovePos), facing);
    }

    //OnEntityInside starts the tilt when an entity stands on the leaf and there is no redstone signal, maps to vanilla entityInside
    public override void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Entity? entity)
    {
        if (entity is null) return;
        if (state.GetValue(TILT) != StateTilt.none) return;
        if (!CanEntityTilt(pos, entity) || level.HasNeighborSignal(pos)) return;
        SetTiltAndScheduleTick(state, level, pos, StateTilt.unstable, null);
    }

    //Tick advances the tilt stage and resets when powered, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.HasNeighborSignal(pos))
        {
            ResetTilt(state, level, pos);
            return;
        }
        var tilt = state.GetValue(TILT);
        if (tilt == StateTilt.unstable)
            SetTiltAndScheduleTick(state, level, pos, StateTilt.partial, TiltDownSound);
        else if (tilt == StateTilt.partial)
            SetTiltAndScheduleTick(state, level, pos, StateTilt.full, TiltDownSound);
        else if (tilt == StateTilt.full)
            ResetTilt(state, level, pos);
    }

    //NeighborChanged resets the tilt immediately when a redstone signal arrives, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        if (level.HasNeighborSignal(pos)) ResetTilt(state, level, pos);
    }

    //CanEntityTilt an entity can tilt the leaf when grounded above the 11 pixel leaf height, maps to vanilla canEntityTilt
    private static bool CanEntityTilt(BlockPos pos, NacreCraft.Registry.Entity entity)
        => entity.OnGround && entity.Pos.Y > pos.Y + 0.6875;

    //PlayTiltSound plays the tilt sound at a random pitch, maps to vanilla playTiltSound
    private static void PlayTiltSound(ServerLevel level, BlockPos pos, SoundEvent tiltSound)
        => level.PlaySound(tiltSound, SoundSource.Blocks, pos, 1.0f, Mth.NextFloat(level.Random, 0.8f, 1.2f));

    //SetTiltAndScheduleTick changes the tilt, plays the sound and schedules the next stage, maps to vanilla setTiltAndScheduleTick
    private static void SetTiltAndScheduleTick(BlockState state, ServerLevel level, BlockPos pos, StateTilt tilt,
        SoundEvent? sound)
    {
        SetTilt(state, level, pos, tilt);
        if (sound is not null) PlayTiltSound(level, pos, sound);
        var delay = tilt switch
        {
            StateTilt.unstable => UnstableDelay,
            StateTilt.partial => PartialDelay,
            StateTilt.full => FullDelay,
            _ => -1,
        };
        if (delay != -1)
        {
            var owner = state.Owner;
            level.ScheduleTick(pos, owner, delay);
        }
    }

    //ResetTilt returns the leaf to none and plays the tilt up sound when it was tilted, maps to vanilla resetTilt
    private static void ResetTilt(BlockState state, ServerLevel level, BlockPos pos)
    {
        SetTilt(state, level, pos, StateTilt.none);
        if (state.GetValue(TILT) != StateTilt.none) PlayTiltSound(level, pos, TiltUpSound);
    }

    //SetTilt writes the new tilt state and emits a block change vibration for vibrating tilt stages, maps to vanilla setTilt
    private static void SetTilt(BlockState state, ServerLevel level, BlockPos pos, StateTilt tilt)
    {
        var previousTilt = state.GetValue(TILT);
        level.SetBlock(pos, state.SetValue(TILT, tilt), BlockUpdateFlags.Clients);
        if (tilt != StateTilt.unstable && tilt != previousTilt)
            level.GameEvent(null, NacreCraft.Registry.GameEvent.BlockChange, pos);
    }

    //GetStateForPlacement inherits facing from a dripleaf below and preserves water, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetPlacementState(level, pos, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetPlacementState(level, pos, horizontalFacing);

    private BlockState GetPlacementState(ServerLevel level, BlockPos pos, Direction horizontalFacing)
    {
        var belowState = level.GetBlockState(pos.Offset(Direction.Down));
        var fluidState = level.GetFluidState(pos);
        var belowIsDripleafPart = belowState is { } below
            && (below.Owner.Id.Path == "big_dripleaf" || below.Owner.Id.Path == "big_dripleaf_stem");
        var facing = belowIsDripleafPart && belowState is { } dripleafBelow && dripleafBelow.HasProperty(FACING)
            ? dripleafBelow.GetValue(FACING).ToPrimitive()
            : horizontalFacing.Opposite;
        return DefaultBlockState
            .SetValue(WATERLOGGED, fluidState.IsSourceOfType(Fluids.Water))
            .SetValue(FACING, facing.ToState());
    }
}
