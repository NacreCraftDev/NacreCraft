using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Animal.Bee;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//BeehiveBlock beehive and bee nest, maps to vanilla net.minecraft.world.level.block.BeehiveBlock
//Stores bees and honey; at full honey shears or bottles harvest honeycomb or honey and reset the hive
public class BeehiveBlock : BaseEntityBlock
{
    //HoneyLevelProperty honey level 0..5, maps to vanilla HONEY_LEVEL
    public static readonly IntegerProperty HoneyLevelProperty = new("honey_level", 0, 5);

    //MaxHoneyLevels level at which honey can be harvested, maps to vanilla MAX_HONEY_LEVELS
    public const int MaxHoneyLevels = 5;

    private static readonly SoundEvent ShearSound = new(Identifier.WithDefaultNamespace("block.beehive.shear"));
    private static readonly SoundEvent BottleFillSound = new(Identifier.WithDefaultNamespace("item.bottle.fill"));

    private readonly string _name;

    public BeehiveBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance beehive 0.6 and bee nest 0.3, maps to vanilla strength
    public override float ExplosionResistance => _name == "bee_nest" ? 0.3f : 0.6f;

    //Properties states follow facing|honey_level in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["facing"] = BlockStateProperties.HorizontalFacing,
        ["honey_level"] = HoneyLevelProperty,
    };

    //Default state faces north with no honey, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(BlockStateProperties.HorizontalFacing, StateDirection.north)
            .SetValue(HoneyLevelProperty, 0);

    //DestroySpeed beehive 0.6 and bee nest 0.3, maps to vanilla strength
    public override float DestroySpeed => _name == "bee_nest" ? 0.3f : 0.6f;

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator output equals the honey level, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => state.GetValue(HoneyLevelProperty);

    //NewBlockEntity creates the beehive block entity holding occupants and honey state, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new BeehiveBlockEntity(pos);

    //UseOn item interaction harvests honeycomb with shears or honey with a glass bottle at full honey, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (held.IsEmpty()) return false;
        var honeyLevel = state.GetValue(HoneyLevelProperty);
        if (honeyLevel < MaxHoneyLevels) return false;
        var item = held.GetItem();
        var path = item.Id.Path;
        var hiveEmptied = false;
        if (path == "shears")
        {
            var honeycomb = StackOf("honeycomb", 3);
            BlockBehaviour.PopResource(level, pos, honeycomb);
            level.PlaySound(ShearSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
            if (player.GameType != GameType.Creative) held.Shrink(1);
            hiveEmptied = true;
            level.GameEvent(player, GameEvent.Shear, pos);
        }
        else if (path == "glass_bottle")
        {
            held.Shrink(1);
            level.PlaySound(BottleFillSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
            var honeyBottle = StackOf("honey_bottle", 1);
            if (held.IsEmpty()) player.SetItemInHand(hand, honeyBottle);
            else if (!player.Inventory.Add(honeyBottle)) player.Drop(honeyBottle, false, false);
            hiveEmptied = true;
            level.GameEvent(player, GameEvent.FluidPickup, pos);
        }
        if (!hiveEmptied) return false;
        player.AwardStat(GameStats.ItemUsed.Get(item));
        if (!Blocks.CampfireBlock.IsSmokeyPos(level, pos))
        {
            ReleaseBeesAndResetHoneyLevel(level, state, pos, player);
        }
        else
        {
            ResetHoneyLevel(level, state, pos);
        }
        return true;
    }

    //UseOn bare-hand overload forwards the main hand to the hand-aware interaction, maps to vanilla useWithoutItem path
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
        => UseOn(level, player, pos, state, face, InteractionHand.MainHand);

    //HiveContainsBees whether the hive holds any bees, maps to vanilla hiveContainsBees
    private static bool HiveContainsBees(ServerLevel level, BlockPos pos)
        => level.GetBlockEntity<BeehiveBlockEntity>(pos) is { } hive && !hive.IsEmpty();

    //ReleaseBeesAndResetHoneyLevel resets the honey level and releases all bees, maps to vanilla releaseBeesAndResetHoneyLevel
    public void ReleaseBeesAndResetHoneyLevel(ServerLevel level, BlockState state, BlockPos pos, ServerPlayer? player)
    {
        ResetHoneyLevel(level, state, pos);
        if (level.GetBlockEntity<BeehiveBlockEntity>(pos) is { } hive)
            hive.EmptyAllLivingFromHive(player, state, BeehiveBlockEntity.BeeReleaseStatus.Emergency);
        if (HiveContainsBees(level, pos)) AngerNearbyBees(level, pos);
    }

    private static void AngerNearbyBees(ServerLevel level, BlockPos pos)
    {
        var area = new AABB(pos.X - 8.0, pos.Y - 6.0, pos.Z - 8.0, pos.X + 9.0, pos.Y + 7.0, pos.Z + 9.0);
        var bees = level.GetEntitiesOfClass<Bee>(area);
        if (bees.Count == 0) return;
        var players = level.GetEntitiesOfClass<Player>(area,
            player => !player.IsSpectator() && !player.IsRemoved);
        if (players.Count == 0) return;
        foreach (var bee in bees)
        {
            if (bee.GetTarget() is not null) continue;
            bee.SetTarget(players[level.Random.NextInt(players.Count)]);
        }
    }

    //ResetHoneyLevel sets the honey level back to zero, maps to vanilla resetHoneyLevel
    public void ResetHoneyLevel(ServerLevel level, BlockState state, BlockPos pos)
        => level.SetBlock(pos, state.SetValue(HoneyLevelProperty, 0), 3);

    //GetStateForPlacement faces opposite the player's horizontal facing, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => DefaultBlockState.SetValue(BlockStateProperties.HorizontalFacing,
            horizontalFacing.Opposite.ToState());

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
        => GetStateForPlacement(level, pos, face, horizontalFacing);

    //Rotate turns the facing with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
        => state.SetValue(BlockStateProperties.HorizontalFacing,
            StructureTransforms.Rotate(rotation, state.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive()).ToState());

    //Mirror mirrors the facing, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
        => Rotate(state, StructureTransforms.GetRotation(mirror,
            state.GetValue(BlockStateProperties.HorizontalFacing).ToPrimitive()));

    //PlayerDestroy releases any remaining bees and angers nearby bees when the hive is broken, maps to vanilla playerDestroy
    public override void PlayerDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        base.PlayerDestroy(level, player, pos, state);
        if (level.GetBlockEntity<BeehiveBlockEntity>(pos) is { } hive)
        {
            hive.EmptyAllLivingFromHive(player, state, BeehiveBlockEntity.BeeReleaseStatus.Emergency);
            Containers.UpdateNeighboursAfterDestroy(state, level, pos);
            AngerNearbyBees(level, pos);
        }
    }

    //UpdateShape releases the hive if a neighbouring fire block appears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (neighbourState.Owner.Id.Path is "fire" or "soul_fire"
            && level.GetBlockEntity<BeehiveBlockEntity>(pos) is { } hive)
            hive.EmptyAllLivingFromHive(null, state, BeehiveBlockEntity.BeeReleaseStatus.Emergency);
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //OnExplosionHit releases bees when a blast destroys the hive, maps to vanilla onExplosionHit
    public override void OnExplosionHit(BlockState state, ServerLevel level, BlockPos pos, Explosion explosion,
        Action<ItemStack, BlockPos> onHit)
    {
        if (level.GetBlockEntity<BeehiveBlockEntity>(pos) is { } hive)
            hive.EmptyAllLivingFromHive(null, state, BeehiveBlockEntity.BeeReleaseStatus.Emergency);
        AngerNearbyBees(level, pos);
        base.OnExplosionHit(state, level, pos, explosion, onHit);
    }

    //PlayerWillDestroy drops the hive item with its honey state when a creative player breaks a non-empty hive, maps to vanilla playerWillDestroy
    public override void PlayerWillDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        if (player.GameType == GameType.Creative && level.GameRules?.GetBool(GameRules.BlockDrops) != false)
        {
            var honeyLevel = state.GetValue(HoneyLevelProperty);
            if (honeyLevel > 0)
            {
                var item = NacreCraft.Game.World.Items.Items.ItemForBlock(this);
                if (item is not null && !ReferenceEquals(item, NacreCraft.Game.World.Items.Items.AIR))
                {
                    var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
                    stack.Set<object>(DataComponents.BLOCK_STATE,
                        BlockItemStateProperties.Empty.With(HoneyLevelProperty, honeyLevel));
                    BlockBehaviour.PopResource(level, pos, stack);
                }
            }
        }
        base.PlayerWillDestroy(level, player, pos, state);
    }

    private static ItemStack StackOf(string path, int count)
    {
        var item = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(path));
        return item is null || ReferenceEquals(item, NacreCraft.Game.World.Items.Items.AIR)
            ? ItemStack.Empty
            : new ItemStack(item.BuiltInRegistryHolder, count, DataComponentPatch.Empty);
    }
}
