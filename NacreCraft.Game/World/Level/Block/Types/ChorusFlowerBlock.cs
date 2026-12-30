using NacreCraft.Codec;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//ChorusFlowerBlock chorus flower, maps to vanilla net.minecraft.world.level.block.ChorusFlowerBlock
//The growing tip of a chorus plant ages from 0 to 5; random ticks either grow upward, branch sideways or turn into
//a dead age five flower. It drops when its support disappears and can be broken by projectiles
public class ChorusFlowerBlock : BlockBehaviour
{
    //DeadAge age of a flower that no longer grows, maps to vanilla DEAD_AGE
    public const int DeadAge = 5;

    //AgeProperty chorus flower age 0-5, maps to vanilla AGE (BlockStateProperties.AGE_5)
    public static readonly IntegerProperty AgeProperty = new("age", 0, 5);

    //ShapeBlockSupport smaller support shape offered upward to attachments, maps to vanilla SHAPE_BLOCK_SUPPORT
    private static readonly VoxelShape ShapeBlockSupport = NacreCraft.Registry.Block.Column(14.0, 0.0, 15.0);

    //HorizontalDirections the four horizontal directions in Direction.Plane.HORIZONTAL iteration order
    private static readonly Direction[] HorizontalDirections =
        { Direction.North, Direction.South, Direction.West, Direction.East };

    private readonly string _name;
    private readonly NacreCraft.Registry.Block? _plant;

    //CODEC chorus flower type codec, maps to vanilla ChorusFlowerBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<ChorusFlowerBlock, NacreCraft.Registry.Block, BlockPropertiesUnit>(
            BlockCodecs.BlockRefCodec.FieldOf("plant")
                .ForGetter<ChorusFlowerBlock, NacreCraft.Registry.Block>(block => block.Plant),
            BlockCodecs.PropertiesField<ChorusFlowerBlock>(),
            (plant, _) => new ChorusFlowerBlock("chorus_flower", plant)));

    public ChorusFlowerBlock(string name) : this(name, null) { }

    public ChorusFlowerBlock(string name, NacreCraft.Registry.Block? plant)
    {
        _name = name;
        _plant = plant;
    }

    //Plant the chorus plant this flower belongs to, maps to vanilla ChorusFlowerBlock.plant
    public NacreCraft.Registry.Block Plant
        => _plant ?? Blocks.GetBlock(_name == "chorus_flower" ? "chorus_plant" : _name.Replace("_flower", "_plant", StringComparison.Ordinal));

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Properties states follow age in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["age"] = AgeProperty,
    };

    protected override BlockState CreateDefaultState() => base.CreateDefaultState().SetValue(AgeProperty, 0);

    //Chorus flowers take part in random ticks and are destroyed by pistons, maps to vanilla Properties
    public override bool RandomTicks => true;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetBlockSupportShape the flower offers a smaller fourteen by fifteen support face, maps to vanilla getBlockSupportShape
    public override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        => ShapeBlockSupport;

    //UpdateShape schedules a survival check when support disappears below or sideways, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour != Direction.Up && !CanSurvive(level, pos, state))
            level.ScheduleTick(pos, this, 1);
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Tick destroys the flower with drops when it can no longer survive, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!CanSurvive(level, pos, state))
            level.BlockUpdateSink?.DestroyBlock(pos, true, BlockUpdateFlags.UpdateLimitDefault);
    }

    //CanSurvive the flower needs a plant or support below, or exactly one horizontal plant neighbor with all others air
    //and air directly below, maps to vanilla canSurvive
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowState = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
        if (IsPlant(belowState) || belowState.Is(BlockTags.SupportsChorusFlower)) return true;
        if (!belowState.IsAir) return false;
        var oneNeighbor = false;
        foreach (var direction in HorizontalDirections)
        {
            var neighborState = level.GetBlockState(pos.Offset(direction)) ?? Blocks.AIR.DefaultBlockState;
            if (IsPlant(neighborState))
            {
                if (oneNeighbor) return false;
                oneNeighbor = true;
                continue;
            }
            if (neighborState.IsAir) continue;
            return false;
        }
        return oneNeighbor;
    }

    //RandomTick grows the plant upward, branches sideways or dies depending on age and surrounding space, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        var above = pos.Offset(Direction.Up);
        if (level.GetBlockState(above) is not { IsAir: true }) return;
        if (above.Y >= level.MaxBuildHeight) return;
        var currentAge = state.GetValue(AgeProperty);
        if (currentAge >= DeadAge) return;
        var growUpwards = false;
        var pillarOnSupportBlock = false;
        var belowState = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
        if (belowState.Is(BlockTags.SupportsChorusFlower))
        {
            growUpwards = true;
        }
        else if (IsPlant(belowState))
        {
            var height = 1;
            for (var i = 0; i < 4; i++)
            {
                var testState = level.GetBlockState(pos.Offset(0, -(height + 1), 0))
                                ?? Blocks.AIR.DefaultBlockState;
                if (IsPlant(testState))
                {
                    height++;
                    continue;
                }
                if (!testState.Is(BlockTags.SupportsChorusFlower)) break;
                pillarOnSupportBlock = true;
                break;
            }
            if (height < 2 || height <= random.NextInt(pillarOnSupportBlock ? 5 : 4)) growUpwards = true;
        }
        else if (belowState.IsAir)
        {
            growUpwards = true;
        }
        if (growUpwards && AllNeighborsEmpty(level, above, null)
            && (level.GetBlockState(pos.Offset(0, 2, 0)) is { IsAir: true }))
        {
            level.SetBlock(pos,
                ChorusPlantBlock.GetStateWithConnections(level, pos, Blocks.GetState("chorus_plant")),
                BlockUpdateFlags.Clients);
            PlaceGrownFlower(level, above, currentAge);
        }
        else if (currentAge < DeadAge - 1)
        {
            var branchAttempts = random.NextInt(4);
            if (pillarOnSupportBlock) branchAttempts++;
            var createdBranch = false;
            for (var i = 0; i < branchAttempts; i++)
            {
                var direction = HorizontalDirections[random.NextInt(HorizontalDirections.Length)];
                var target = pos.Offset(direction);
                if (level.GetBlockState(target) is not { IsAir: true }) continue;
                if (level.GetBlockState(target.Offset(Direction.Down)) is not { IsAir: true }) continue;
                if (!AllNeighborsEmpty(level, target, direction.Opposite)) continue;
                PlaceGrownFlower(level, target, currentAge + 1);
                createdBranch = true;
            }
            if (createdBranch)
                level.SetBlock(pos,
                    ChorusPlantBlock.GetStateWithConnections(level, pos, Blocks.GetState("chorus_plant")),
                    BlockUpdateFlags.Clients);
            else
                PlaceDeadFlower(level, pos);
        }
        else
        {
            PlaceDeadFlower(level, pos);
        }
    }

    //PlaceGrownFlower places a living flower of the given age and plays the grow event, maps to vanilla placeGrownFlower
    private void PlaceGrownFlower(ServerLevel level, BlockPos pos, int age)
    {
        level.SetBlock(pos, DefaultBlockState.SetValue(AgeProperty, age), BlockUpdateFlags.Clients);
        level.LevelEvent(1033, pos, 0);
    }

    //PlaceDeadFlower places the dead age five flower and plays the die event, maps to vanilla placeDeadFlower
    private void PlaceDeadFlower(ServerLevel level, BlockPos pos)
    {
        level.SetBlock(pos, DefaultBlockState.SetValue(AgeProperty, DeadAge), BlockUpdateFlags.Clients);
        level.LevelEvent(1034, pos, 0);
    }

    //AllNeighborsEmpty whether all four horizontal neighbors are air except the ignored direction, maps to vanilla allNeighborsEmpty
    private static bool AllNeighborsEmpty(ServerLevel level, BlockPos pos, Direction? ignore)
    {
        foreach (var direction in HorizontalDirections)
        {
            if (ignore is { } skip && direction == skip) continue;
            if (level.GetBlockState(pos.Offset(direction)) is not { IsAir: true }) return false;
        }
        return true;
    }

    //GeneratePlant grows a full chorus plant starting at the target with the given horizontal spread limit, maps to vanilla generatePlant
    public static void GeneratePlant(ServerLevel level, BlockPos target, RandomSource random, int maxHorizontalSpread)
    {
        level.SetBlock(target,
            ChorusPlantBlock.GetStateWithConnections(level, target, Blocks.GetState("chorus_plant")),
            BlockUpdateFlags.Clients);
        GrowTreeRecursive(level, target, random, target, maxHorizontalSpread, 0);
    }

    //GrowTreeRecursive recursive chorus plant generation with branching and a dead flower at branch tips, maps to vanilla growTreeRecursive
    private static void GrowTreeRecursive(ServerLevel level, BlockPos current, RandomSource random, BlockPos startPos,
        int maxHorizontalSpread, int depth)
    {
        var height = random.NextInt(4) + 1;
        if (depth == 0) height++;
        for (var i = 0; i < height; i++)
        {
            var target = current.Offset(0, i + 1, 0);
            if (!AllNeighborsEmpty(level, target, null)) return;
            var plantState = Blocks.GetState("chorus_plant");
            level.SetBlock(target, ChorusPlantBlock.GetStateWithConnections(level, target, plantState),
                BlockUpdateFlags.Clients);
            var below = target.Offset(Direction.Down);
            level.SetBlock(below, ChorusPlantBlock.GetStateWithConnections(level, below, plantState),
                BlockUpdateFlags.Clients);
        }
        var placedStem = false;
        if (depth < 4)
        {
            var stems = random.NextInt(4);
            if (depth == 0) stems++;
            for (var i = 0; i < stems; i++)
            {
                var direction = HorizontalDirections[random.NextInt(HorizontalDirections.Length)];
                var branch = current.Offset(0, height, 0).Offset(direction);
                if (Math.Abs(branch.X - startPos.X) >= maxHorizontalSpread
                    || Math.Abs(branch.Z - startPos.Z) >= maxHorizontalSpread) continue;
                if (level.GetBlockState(branch) is not { IsAir: true }) continue;
                if (level.GetBlockState(branch.Offset(Direction.Down)) is not { IsAir: true }) continue;
                if (!AllNeighborsEmpty(level, branch, direction.Opposite)) continue;
                placedStem = true;
                var plantState = Blocks.GetState("chorus_plant");
                level.SetBlock(branch, ChorusPlantBlock.GetStateWithConnections(level, branch, plantState),
                    BlockUpdateFlags.Clients);
                var back = branch.Offset(direction.Opposite);
                level.SetBlock(back, ChorusPlantBlock.GetStateWithConnections(level, back, plantState),
                    BlockUpdateFlags.Clients);
                GrowTreeRecursive(level, branch, random, startPos, maxHorizontalSpread, depth + 1);
            }
        }
        if (!placedStem)
            level.SetBlock(current.Offset(0, height, 0),
                Blocks.GetState("chorus_flower").TrySetValue(AgeProperty, DeadAge),
                BlockUpdateFlags.Clients);
    }

    //OnProjectileHit breaks the flower with drops when hit by a projectile, maps to vanilla onProjectileHit
    public override void OnProjectileHit(ServerLevel level, BlockState state, BlockHitResult hit,
        NacreCraft.Game.World.Entity.Projectile projectile)
        => level.BlockUpdateSink?.DestroyBlock(hit.BlockPos, true, BlockUpdateFlags.UpdateLimitDefault);

    //IsPlant whether the state is the chorus plant block, maps to state.is(Blocks.CHORUS_PLANT)
    private static bool IsPlant(BlockState state)
    {
        var plant = Blocks.GetBlock("chorus_plant");
        return !plant.IsAir && ReferenceEquals(state.Owner, plant);
    }
}
