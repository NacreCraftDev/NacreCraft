using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using BellAttachType = NacreCraft.Registry.Enums.BellAttachType;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//BellBlock bell, maps to vanilla net.minecraft.world.level.block.BellBlock
//Can hang from ceilings, stand on floors or attach to walls; ringing it powers nearby redstone and plays the bell sound
public class BellBlock : BaseEntityBlock
{
    //FacingProperty horizontal facing, maps to vanilla FACING
    public static readonly EnumProperty<StateDirection> FacingProperty = BlockStateProperties.HorizontalFacing;

    //AttachmentProperty how the bell is attached to its support, maps to vanilla ATTACHMENT
    public static readonly EnumProperty<BellAttachType> AttachmentProperty = new("attachment", new[]
    {
        BellAttachType.floor, BellAttachType.ceiling, BellAttachType.single_wall, BellAttachType.double_wall,
    });

    //PoweredProperty whether the bell is emitting a redstone signal, maps to vanilla POWERED
    public static readonly BooleanProperty PoweredProperty = BlockStateProperties.Powered;

    private static readonly SoundEvent BellBlockSound = new(Identifier.WithDefaultNamespace("block.bell.use"));

    private static readonly VoxelShape BellShape = Shapes.Or(
        RegBlock.Column(6.0, 6.0, 13.0), RegBlock.Column(8.0, 4.0, 6.0));
    private static readonly VoxelShape ShapeCeiling = Shapes.Or(BellShape, RegBlock.Column(2.0, 13.0, 16.0));
    private static readonly Dictionary<Direction.Axis, VoxelShape> ShapeFloor =
        Shapes.RotateHorizontalAxis(RegBlock.Cube(16.0, 16.0, 8.0));
    private static readonly Dictionary<Direction.Axis, VoxelShape> ShapeDoubleWall =
        Shapes.RotateHorizontalAxis(Shapes.Or(BellShape, RegBlock.Column(2.0, 16.0, 13.0, 15.0)));
    private static readonly Dictionary<Direction, VoxelShape> ShapeSingleWall =
        Shapes.RotateHorizontal(Shapes.Or(BellShape, RegBlock.BoxZ(2.0, 13.0, 15.0, 0.0, 13.0)));

    private readonly string _name;

    public BellBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance bell blast resistance 5, maps to vanilla strength(5.0f)
    public override float ExplosionResistance => 5.0f;

    //Properties states follow attachment|facing|powered in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["attachment"] = AttachmentProperty,
        ["facing"] = FacingProperty,
        ["powered"] = PoweredProperty,
    };

    //Default state faces north, stands on the floor and is unpowered, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, StateDirection.north)
            .SetValue(AttachmentProperty, BellAttachType.floor)
            .SetValue(PoweredProperty, false);

    //DestroySpeed bell hardness 5, maps to vanilla strength(5.0f)
    public override float DestroySpeed => 5.0f;

    //Bells are destroyed by pistons, maps to vanilla pushReaction(DESTROY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //NewBlockEntity creates the bell block entity tracking ring animation and resonation, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new BellBlockEntity(pos);

    //NeighborChanged rings on a rising signal edge and tracks the powered flag, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        var signal = level.HasNeighborSignal(pos);
        if (signal == state.GetValue(PoweredProperty)) return;
        if (signal) AttemptToRing(level, pos, null);
        level.SetBlock(pos, state.SetValue(PoweredProperty, signal), 3);
    }

    //OnProjectileHit rings when hit by a projectile, maps to vanilla onProjectileHit
    public override void OnProjectileHit(ServerLevel level, BlockState state, BlockHitResult hit, Projectile projectile)
    {
        NacreCraft.Game.World.Entity.Player? owner = null;
        if (projectile.OwnerUuid is { } uuid) owner = level.GetEntity(uuid) as NacreCraft.Game.World.Entity.Player;
        OnHit(level, state, hit, owner, true);
    }

    //UseOn right-click rings the bell when clicked from the proper side, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        var hit = new BlockHitResult(pos, face, Vec3.AtCenterOf(pos), false);
        return OnHit(level, state, hit, player, true);
    }

    //OnHit checks the click side and rings the bell, maps to vanilla onHit
    public bool OnHit(ServerLevel level, BlockState state, BlockHitResult hitResult,
        NacreCraft.Game.World.Entity.Player? player, bool requireHitFromCorrectSide)
    {
        var direction = hitResult.Direction;
        var blockPos = hitResult.BlockPos;
        var properHit = !requireHitFromCorrectSide
            || IsProperHit(state, direction, hitResult.Location.Y - blockPos.Y);
        if (!properHit) return false;
        var didRing = AttemptToRing(player, level, blockPos, direction);
        if (didRing && player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(GameStats.Custom.Get(GameStats.BellRing));
        return true;
    }

    //IsProperHit checks whether the click direction and height can ring the bell, maps to vanilla isProperHit
    private static bool IsProperHit(BlockState state, Direction clickedDirection, double clickY)
    {
        if (clickedDirection.AxisValue == Direction.Axis.Y || clickY > 0.8124) return false;
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        var attachType = state.GetValue(AttachmentProperty);
        return attachType switch
        {
            BellAttachType.floor => facing.AxisValue == clickedDirection.AxisValue,
            BellAttachType.single_wall or BellAttachType.double_wall
                => facing.AxisValue != clickedDirection.AxisValue,
            BellAttachType.ceiling => true,
            _ => false,
        };
    }

    //AttemptToRing rings the bell in its facing direction, maps to vanilla attemptToRing(Level, BlockPos, Direction)
    public bool AttemptToRing(ServerLevel level, BlockPos pos, Direction? direction)
        => AttemptToRing(null, level, pos, direction);

    //AttemptToRing rings the bell, plays the sound and game event, maps to vanilla attemptToRing(Entity, Level, BlockPos, Direction)
    public bool AttemptToRing(NacreCraft.Registry.Entity? ringingEntity, ServerLevel level, BlockPos pos,
        Direction? direction)
    {
        Direction ringDirection;
        if (direction is null)
        {
            if (level.GetBlockState(pos) is not { } state) return false;
            ringDirection = state.GetValue(FacingProperty).ToPrimitive();
        }
        else
        {
            ringDirection = direction.Value;
        }
        if (level.GetBlockEntity<BellBlockEntity>(pos) is not { } bell) return false;
        bell.OnHit(ringDirection);
        level.PlaySound(BellBlockSound, SoundSource.Blocks, pos, 2.0f, 1.0f);
        level.GameEvent(ringingEntity, GameEvent.BlockChange, pos);
        return true;
    }

    private static VoxelShape GetVoxelShape(BlockState state)
    {
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        return state.GetValue(AttachmentProperty) switch
        {
            BellAttachType.floor => ShapeFloor[facing.AxisValue],
            BellAttachType.ceiling => ShapeCeiling,
            BellAttachType.single_wall => ShapeSingleWall[facing],
            BellAttachType.double_wall => ShapeDoubleWall[facing.AxisValue],
            _ => ShapeCeiling,
        };
    }

    public override VoxelShape GetCollisionShape(BlockState state, BlockGetter level, BlockPos pos,
        CollisionContext context) => GetVoxelShape(state);

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => GetVoxelShape(state);

    //GetStateForPlacement picks floor/ceiling/wall attachment and double-wall pairing, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var axis = face.AxisValue;
        if (axis == Direction.Axis.Y)
        {
            var state = DefaultBlockState
                .SetValue(AttachmentProperty, face == Direction.Down ? BellAttachType.ceiling : BellAttachType.floor)
                .SetValue(FacingProperty, horizontalFacing.ToState());
            if (CanSurvive(level, pos, state)) return state;
        }
        else
        {
            var doubleAttached = axis == Direction.Axis.X
                && IsFaceSturdy(level, pos.Offset(Direction.West), Direction.East)
                && IsFaceSturdy(level, pos.Offset(Direction.East), Direction.West)
                || axis == Direction.Axis.Z
                && IsFaceSturdy(level, pos.Offset(Direction.North), Direction.South)
                && IsFaceSturdy(level, pos.Offset(Direction.South), Direction.North);
            var state = DefaultBlockState
                .SetValue(FacingProperty, face.Opposite.ToState())
                .SetValue(AttachmentProperty, doubleAttached ? BellAttachType.double_wall : BellAttachType.single_wall);
            if (CanSurvive(level, pos, state)) return state;
            var canAttachBelow = IsFaceSturdy(level, pos.Offset(Direction.Down), Direction.Up);
            state = state.SetValue(AttachmentProperty,
                canAttachBelow ? BellAttachType.floor : BellAttachType.ceiling);
            if (CanSurvive(level, pos, state)) return state;
        }
        return null;
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //OnExplosionHit rings the bell when the blast can trigger blocks, maps to vanilla onExplosionHit
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (explosion.CanTriggerBlocks) AttemptToRing(level, pos, null);
        base.OnExplosionHit(state, level, pos, explosion, onHit);
    }

    //UpdateShape updates the wall attachment when neighbouring walls change and drops when support is lost, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        var attachment = state.GetValue(AttachmentProperty);
        var connectedDirection = GetConnectedDirection(state).Opposite;
        if (connectedDirection == directionToNeighbour && !CanSurvive(level, pos, state)
            && attachment != BellAttachType.double_wall)
            return Blocks.AIR.DefaultBlockState;
        if (directionToNeighbour.AxisValue == state.GetValue(FacingProperty).ToPrimitive().AxisValue)
        {
            if (attachment == BellAttachType.double_wall
                && !IsFaceSturdy(level, neighbourPos, neighbourState, directionToNeighbour))
                return state.SetValue(AttachmentProperty, BellAttachType.single_wall)
                    .SetValue(FacingProperty, directionToNeighbour.Opposite.ToState());
            if (attachment == BellAttachType.single_wall
                && connectedDirection.Opposite == directionToNeighbour
                && IsFaceSturdy(level, neighbourPos, neighbourState, state.GetValue(FacingProperty).ToPrimitive()))
                return state.SetValue(AttachmentProperty, BellAttachType.double_wall);
        }
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //CanSurvive checks that the support block behind the attachment is sturdy, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var connectionDir = GetConnectedDirection(state).Opposite;
        return CanAttach(level, pos, connectionDir);
    }

    //CanAttach checks whether the neighbour toward direction has a sturdy face, maps to FaceAttachedHorizontalDirectionalBlock.canAttach
    private static bool CanAttach(IBlockReader level, BlockPos pos, Direction direction)
    {
        var neighbourPos = pos.Offset(direction);
        if (level.GetBlockState(neighbourPos) is not { } neighbourState) return false;
        return IsFaceSturdy(level, neighbourPos, neighbourState, direction.Opposite);
    }

    private static bool IsFaceSturdy(IBlockReader level, BlockPos pos, Direction direction)
    {
        if (level.GetBlockState(pos) is not { } state) return false;
        return IsFaceSturdy(level, pos, state, direction);
    }

    private static bool IsFaceSturdy(IBlockReader level, BlockPos pos, BlockState state, Direction direction)
        => state.Owner is BlockBehaviour behaviour && behaviour.IsFaceSturdy(level, pos, state, direction);

    //GetConnectedDirection direction from the bell to its support, maps to vanilla getConnectedDirection
    private static Direction GetConnectedDirection(BlockState state)
        => state.GetValue(AttachmentProperty) switch
        {
            BellAttachType.ceiling => Direction.Down,
            BellAttachType.floor => Direction.Up,
            _ => state.GetValue(FacingProperty).ToPrimitive().Opposite,
        };

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(FacingProperty,
            StructureTransforms.Rotate(rotation, state.GetValue(FacingProperty).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror, state.GetValue(FacingProperty).ToPrimitive()));

    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;
}
