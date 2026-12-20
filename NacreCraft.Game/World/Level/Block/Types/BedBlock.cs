using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Game.World.Entity.Vehicle;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;
using BedPart = NacreCraft.Registry.Enums.BedPart;
using Effect = NacreCraft.Game.World.Items.DyeColor;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//BedBlock bed, maps to vanilla net.minecraft.world.level.block.BedBlock
//Two-block bed with foot and head halves, sleeping and spawn point selection, and a violent explosion when used in exploding dimensions
public class BedBlock : BlockBehaviour
{
    //FacingProperty horizontal facing toward the head, maps to vanilla FACING
    public static readonly EnumProperty<NacreCraft.Registry.Enums.Direction> FacingProperty =
        BlockStateProperties.HorizontalFacing;

    //OccupiedProperty whether a sleeper occupies the bed, maps to vanilla OCCUPIED
    public static readonly BooleanProperty OccupiedProperty = new("occupied");

    //PartProperty foot or head half, maps to vanilla PART
    public static readonly EnumProperty<BedPart> PartProperty = new("part", new[]
    {
        BedPart.head, BedPart.foot,
    });

    //CODEC block type codec carrying the dye color, maps to vanilla BedBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<BedBlock, DyeColor, BlockPropertiesUnit>(
            BlockCodecs.DyeColorCodec.FieldOf("color")
                .ForGetter<BedBlock, DyeColor>(b => b._color),
            BlockCodecs.PropertiesField<BedBlock>(),
            (color, _) => new BedBlock("bed", color)));

    private static readonly Dictionary<Direction, VoxelShape> ShapesByFacing = BuildShapes();

    private readonly string _name;
    private readonly DyeColor _color;

    public BedBlock(string name) : this(name, ColorFromName(name)) { }

    public BedBlock(string name, DyeColor color) : base()
    {
        _name = name;
        _color = color;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance bed blast resistance 0.2, maps to vanilla strength(0.2f)
    public override float ExplosionResistance => 0.2f;

    //Properties states follow facing|occupied|part in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = FacingProperty,
        ["occupied"] = OccupiedProperty,
        ["part"] = PartProperty,
    };

    //Default state faces north, is unoccupied and is the foot half, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(FacingProperty, NacreCraft.Registry.Enums.Direction.north)
            .SetValue(OccupiedProperty, false)
            .SetValue(PartProperty, BedPart.foot);

    //DestroySpeed bed hardness 0.2, maps to vanilla strength(0.2f)
    public override float DestroySpeed => 0.2f;

    //Bed does not occlude light and is destroyed by pistons, maps to vanilla noOcclusion and pushReaction(DESTROY)
    public override bool CanOcclude => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetColor the dye color of the bed, maps to vanilla getColor
    public DyeColor GetColor() => _color;

    //Shapes: a bed platform with two short legs, rotated to all four horizontal facings, maps to vanilla SHAPES
    private static Dictionary<Direction, VoxelShape> BuildShapes()
    {
        var northWestLeg = RegBlock.Box(0.0, 0.0, 0.0, 3.0, 3.0, 3.0);
        var northEastLeg = Shapes.Rotate(northWestLeg, OctahedralGroups.BlockRotY90);
        return Shapes.RotateHorizontal(Shapes.Or(RegBlock.Column(16.0, 3.0, 9.0), northWestLeg, northEastLeg));
    }

    //GetBedOrientation returns the facing of a bed at the position or null when the block is not a bed, maps to vanilla getBedOrientation
    public static Direction? GetBedOrientation(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos) is not { } state) return null;
        return state.Owner is BedBlock ? state.GetValue(FacingProperty).ToPrimitive() : null;
    }

    //GetBedOrientation block-getter overload, maps to vanilla getBedOrientation
    public static Direction? GetBedOrientation(BlockGetter level, BlockPos pos)
    {
        var state = level.GetBlockState(pos.X, pos.Y, pos.Z);
        return state.Owner is BedBlock ? state.GetValue(FacingProperty).ToPrimitive() : null;
    }

    //GetConnectedDirection direction from this half to the other half, maps to vanilla getConnectedDirection
    public static Direction GetConnectedDirection(BlockState state)
    {
        var facing = state.GetValue(FacingProperty).ToPrimitive();
        return state.GetValue(PartProperty) == BedPart.head ? facing.Opposite : facing;
    }

    //GetBlockType classifies a half as the first or second block of the double-block pair, maps to vanilla getBlockType
    public static DoubleBlockCombiner.BlockType GetBlockType(BlockState state)
        => state.GetValue(PartProperty) == BedPart.head
            ? DoubleBlockCombiner.BlockType.First
            : DoubleBlockCombiner.BlockType.Second;

    //GetNeighbourDirection direction from the given half to the other half, maps to vanilla getNeighbourDirection
    private static Direction GetNeighbourDirection(BedPart part, Direction facing)
        => part == BedPart.foot ? facing : facing.Opposite;

    //UseOn right-click sleeps in the bed, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (state.GetValue(PartProperty) != BedPart.head)
        {
            var headPos = pos.Offset(state.GetValue(FacingProperty).ToPrimitive());
            if (level.GetBlockState(headPos) is not { } headState || !ReferenceEquals(headState.Owner, this))
                return true;
            pos = headPos;
            state = headState;
        }
        if (IsExplodingDimension(level))
        {
            Explode(level, pos, state);
            return true;
        }
        if (state.GetValue(OccupiedProperty))
        {
            player.SendOverlayMessage(Component.Translatable("block.minecraft.bed.occupied"));
            return true;
        }
        //Begin sleeping; NC has no full BedSleepingProblem/respawn-config layer, so the sleeping flag, spawn point and stat are set here
        player.IsSleeping = true;
        player.SleepTimer = 0;
        var respawnPos = new Vec3(pos.X + 0.5, pos.Y, pos.Z + 0.5);
        if (player.RespawnPos != respawnPos)
        {
            player.RespawnPos = respawnPos;
            player.RespawnAngle = player.Yaw;
        }
        player.AwardStat(GameStats.Custom.Get(GameStats.CustomStat("sleep_in_bed")));
        return true;
    }

    //IsExplodingDimension whether beds explode in this dimension, matching the vanilla BedRule.ExplodesRule for the nether and end
    private static bool IsExplodingDimension(ServerLevel level)
    {
        var dimension = level.Dimension.Path;
        return dimension == "the_nether" || dimension == "the_end";
    }

    //Explode removes both halves and detonates the bed, maps to the exploding branch of vanilla useWithoutItem and explode
    private static void Explode(ServerLevel level, BlockPos headPos, BlockState headState)
    {
        level.SetBlock(headPos, Blocks.AIR.DefaultBlockState, BlockUpdateFlags.All);
        var footPos = headPos.Offset(headState.GetValue(FacingProperty).ToPrimitive().Opposite);
        if (level.GetBlockState(footPos) is { Owner: BedBlock } footState)
            level.SetBlock(footPos, Blocks.AIR.DefaultBlockState, BlockUpdateFlags.All);
        var center = Vec3.AtCenterOf(headPos);
        var source = CreateBadRespawnPointSource(center);
        new ServerExplosion(level, null, source, null, center, 5.0f, true, BlockInteraction.Destroy).Explode();
    }

    //CreateBadRespawnPointSource builds the bad_respawn_point damage source, maps to damageSources.badRespawnPointExplosion
    private static DamageSource CreateBadRespawnPointSource(Vec3 center)
    {
        var type = BuiltInRegistries.DAMAGE_TYPE.GetValue(DamageTypes.BAD_RESPAWN_POINT)
            ?? new DamageType("badRespawnPoint", DamageScaling.ALWAYS, 0.1f, DamageEffects.HURT,
                DeathMessageType.INTENTIONAL_GAME_DESIGN);
        return new DamageSource(BuiltInRegistries.DAMAGE_TYPE.WrapAsHolder(type), null, null, center);
    }

    //UpdateShape copies the occupied flag from the other half or drops when the other half is gone, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        var neighborDirection = GetNeighbourDirection(state.GetValue(PartProperty),
            state.GetValue(FacingProperty).ToPrimitive());
        if (directionToNeighbour == neighborDirection)
        {
            if (ReferenceEquals(neighbourState.Owner, this)
                && neighbourState.GetValue(PartProperty) != state.GetValue(PartProperty))
                return state.SetValue(OccupiedProperty, neighbourState.GetValue(OccupiedProperty));
            return Blocks.AIR.DefaultBlockState;
        }
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //PlayerWillDestroy removes the head half without drops when a creative player breaks the foot, maps to vanilla playerWillDestroy
    public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        if (player.GameType == NacreCraft.Game.World.Level.GameType.Creative
            && state.GetValue(PartProperty) == BedPart.foot)
        {
            var headPos = pos.Offset(GetNeighbourDirection(BedPart.foot,
                state.GetValue(FacingProperty).ToPrimitive()));
            if (level.GetBlockState(headPos) is { } headState
                && ReferenceEquals(headState.Owner, this)
                && headState.GetValue(PartProperty) == BedPart.head)
            {
                level.SetBlock(headPos, Blocks.AIR.DefaultBlockState, 35);
                level.LevelEvent(LevelEvent.ParticlesDestroyBlock, headPos, headState.Id);
            }
        }
        base.PlayerWillDestroy(level, player, pos, state);
    }

    //GetStateForPlacement faces the player's horizontal direction and requires the head cell to be replaceable, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
    {
        var relative = pos.Offset(horizontalFacing);
        if (!level.WorldBorder.IsWithinBounds(relative)) return null;
        if (level.GetBlockState(relative) is not { Owner: BlockBehaviour target } || !target.CanBeReplaced) return null;
        return DefaultBlockState.SetValue(FacingProperty, horizontalFacing.ToState());
    }

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //SetPlacedBy places the matching head half at the facing cell, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
    {
        var headState = state.SetValue(PartProperty, BedPart.head);
        level.SetBlock(pos.Offset(state.GetValue(FacingProperty).ToPrimitive()), headState, BlockUpdateFlags.All);
    }

    //GetShape rotated by the direction from this half to the other, maps to vanilla getShape
    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => ShapesByFacing[GetConnectedDirection(state).Opposite];

    //FindStandUpPosition finds a safe standing location around a bed, maps to vanilla findStandUpPosition
    public static Optional<Vec3> FindStandUpPosition(EntityType<object> type, ServerLevel level, BlockPos pos,
        Direction forward, float yaw)
    {
        var right = forward.ClockWise;
        var side = right.IsFacingAngle(yaw) ? right.Opposite : right;
        var offsets = BedStandUpOffsets(forward, side);
        var safe = FindStandUpPositionAtOffset(type, level, pos, offsets, true);
        return safe.IsPresent ? safe : FindStandUpPositionAtOffset(type, level, pos, offsets, false);
    }

    private static Optional<Vec3> FindStandUpPositionAtOffset(EntityType<object> type, ServerLevel level,
        BlockPos pos, int[][] offsets, bool checkDangerous)
    {
        foreach (var offset in offsets)
        {
            var candidate = new BlockPos(pos.X + offset[0], pos.Y, pos.Z + offset[1]);
            if (DismountHelper.FindSafeDismountLocation(type, level, candidate, checkDangerous) is { } location)
                return Optional<Vec3>.Of(location);
        }
        return Optional<Vec3>.Empty();
    }

    private static int[][] BedStandUpOffsets(Direction forward, Direction side)
    {
        var surround = BedSurroundStandUpOffsets(forward, side);
        var above = BedAboveStandUpOffsets(forward);
        var result = new int[surround.Length + above.Length][];
        Array.Copy(surround, result, surround.Length);
        Array.Copy(above, 0, result, surround.Length, above.Length);
        return result;
    }

    private static int[][] BedSurroundStandUpOffsets(Direction forward, Direction side) => new[]
    {
        new[] { side.StepX, side.StepZ },
        new[] { side.StepX - forward.StepX, side.StepZ - forward.StepZ },
        new[] { side.StepX - forward.StepX * 2, side.StepZ - forward.StepZ * 2 },
        new[] { -forward.StepX * 2, -forward.StepZ * 2 },
        new[] { -side.StepX - forward.StepX * 2, -side.StepZ - forward.StepZ * 2 },
        new[] { -side.StepX - forward.StepX, -side.StepZ - forward.StepZ },
        new[] { -side.StepX, -side.StepZ },
        new[] { -side.StepX + forward.StepX, -side.StepZ + forward.StepZ },
        new[] { forward.StepX, forward.StepZ },
        new[] { side.StepX + forward.StepX, side.StepZ + forward.StepZ },
    };

    private static int[][] BedAboveStandUpOffsets(Direction forward) => new[]
    {
        new[] { 0, 0 },
        new[] { -forward.StepX, -forward.StepZ },
    };

    //IsPathfindable beds are not passable for path finding, maps to vanilla isPathfindable returning false
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //ColorFromName resolves the dye color prefix of a bed registry name
    private static DyeColor ColorFromName(string name)
    {
        const string suffix = "_bed";
        if (!name.EndsWith(suffix, StringComparison.Ordinal)) return DyeColor.White;
        var prefix = name[..^suffix.Length];
        foreach (var color in DyeColor.Values)
            if (color.Name == prefix) return color;
        return DyeColor.White;
    }
}
