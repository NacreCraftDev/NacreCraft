using NacreCraft.Game.Server;
using GameStats = NacreCraft.Game.Stats.Stats;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Level.Material;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;

namespace NacreCraft.Game.World.Level.Block;

//AnvilBlock anvil, maps to vanilla net.minecraft.world.level.block.AnvilBlock
//Faces the player sideways, falls like sand when unsupported and deals anvil fall damage based on distance
public class AnvilBlock : FallingBlock
{
    //FACING horizontal facing, maps to vanilla AnvilBlock.FACING
    public static readonly EnumProperty<StateDirection> FACING = BlockStateProperties.HorizontalFacing;

    //Fall damage per distance and maximum, maps to vanilla FALL_DAMAGE_PER_DISTANCE and FALL_DAMAGE_MAX
    private const float FallDamagePerDistance = 2.0f;
    private const int FallDamageMax = 40;

    //Delay after placement before the fall check, maps to vanilla FallingBlock getDelayAfterPlace
    private const int FallDelay = 2;

    //AnvilAabbShape per-axis shape, 12-wide base, 8x10 neck, 4x8 stem and 10x16 top, rotated between X and Z axes
    private static readonly Dictionary<Direction.Axis, VoxelShape> AnvilShapes = BuildShapes();

    private readonly string _name;

    public AnvilBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow facing in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FACING,
    };

    //Vanilla anvil default state is FACING=north
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0].SetValue(FACING, StateDirection.north);

    //Vanilla anvil hardness 5, needs a pickaxe
    public override float DestroySpeed => 5f;
    public override bool RequiresCorrectToolForDrops => true;

    private static Dictionary<Direction.Axis, VoxelShape> BuildShapes()
    {
        var shape = NacreCraft.Primitives.Phys.Shapes.Or(
            NacreCraft.Registry.Block.Column(12.0, 0.0, 4.0),
            NacreCraft.Primitives.Phys.Shapes.Or(
                NacreCraft.Registry.Block.Column(8.0, 10.0, 4.0, 5.0),
                NacreCraft.Primitives.Phys.Shapes.Or(
                    NacreCraft.Registry.Block.Column(4.0, 8.0, 5.0, 10.0),
                    NacreCraft.Registry.Block.Column(10.0, 16.0, 10.0, 16.0))));
        return NacreCraft.Primitives.Phys.Shapes.RotateHorizontalAxis(shape);
    }

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => AnvilShapes[state.GetValue(FACING).ToPrimitive().AxisValue];

    //GetStateForPlacement faces one quarter turn clockwise of the player's horizontal facing, maps to vanilla
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(FACING, horizontalFacing.ClockWise.ToState());

    //UseOn right-click opens the anvil repair menu, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
    {
        player.OpenMenu(new AnvilMenuProvider(level, pos));
        player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("interact_with_anvil")));
        return true;
    }

    //OnPlace schedules the first fall check, maps to vanilla FallingBlock.onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        base.OnPlace(level, pos, state, oldState, movedByPiston);
        level.ScheduleTick(pos, this, FallDelay);
    }

    //UpdateShape rechecks falling when any neighbor changes, maps to vanilla FallingBlock.updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        level.ScheduleTick(pos, this, FallDelay);
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Tick drops the anvil as a falling block when the cell below is free, maps to vanilla FallingBlock.tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var below = level.GetBlockState(pos.Offset(Direction.Down));
        if (!IsFree(below) || pos.Y < level.MinBuildHeight) return;
        var entity = FallingBlockEntity.Fall(level, pos, state);
        entity.SetHurtsEntities(FallDamagePerDistance, FallDamageMax);
    }

    //IsFree whether a cell lets a falling block move into it, maps to vanilla FallingBlock.isFree
    private static bool IsFree(BlockState? state)
        => state is { } s && (s.IsAir || s.Is(BlockTags.Fire) || !s.FluidState.IsEmpty
            || s.Owner is BlockBehaviour { CanBeReplaced: true });

    //OnLand plays the anvil landing sound event, maps to vanilla onLand
    public override void OnLand(ServerLevel level, BlockPos pos, BlockState state, BlockState replacedBlock,
        FallingBlockEntity entity)
        => level.LevelEvent(LevelEvent.SoundAnvilLand, pos, 0);

    //OnBrokenAfterFall plays the anvil break sound event, maps to vanilla onBrokenAfterFall
    public override void OnBrokenAfterFall(ServerLevel level, BlockPos pos, FallingBlockEntity entity)
        => level.LevelEvent(LevelEvent.SoundAnvilBroken, pos, 0);

    //GetFallDamageSource the falling anvil damage source, maps to vanilla getFallDamageSource
    public override DamageSource? GetFallDamageSource(NacreCraft.Registry.Entity entity)
        => entity is LivingEntity living ? living.DamageSources().Anvil(living) : null;

    //Damage downgrades an anvil one damage stage keeping its facing, maps to vanilla AnvilBlock.damage
    public static BlockState? Damage(BlockState blockState)
    {
        if (blockState.Owner.Id.Path == "anvil")
            return Blocks.GetState("chipped_anvil").SetValue(FACING, blockState.GetValue(FACING));
        if (blockState.Owner.Id.Path == "chipped_anvil")
            return Blocks.GetState("damaged_anvil").SetValue(FACING, blockState.GetValue(FACING));
        return null;
    }

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FACING,
            StructureTransforms.Rotate(rotation, state.GetValue(FACING).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FACING).ToPrimitive()));

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //GetDustColor no map color table is modeled here, returns opaque black as the vanilla fallback would
    public int GetDustColor(BlockState state) => 0;

    //AnvilMenuProvider menu provider bound to the anvil position
    private sealed class AnvilMenuProvider(ServerLevel level, BlockPos pos) : MenuProvider
    {
        public Component DisplayName => Component.Translatable("container.repair");

        public AbstractContainerMenu CreateMenu(int containerId, PlayerInventory inventory, ServerPlayer player)
            => new AnvilMenu(containerId, player, ContainerLevelAccess.Create(level, pos));
    }

}
