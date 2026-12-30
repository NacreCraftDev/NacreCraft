using NacreCraft.Codec;
using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//FlowerPotBlock flower pot and its potted plant variants, maps to vanilla net.minecraft.world.level.block.FlowerPotBlock
//An empty pot accepts a potted block from the held block item; using a filled pot with an empty hand pops its contents back
//Potted eyeblossoms switch between open and closed with the day cycle on random ticks
public class FlowerPotBlock : BlockBehaviour
{
    //Shape small six pixel pot column, maps to vanilla SHAPE
    private static readonly VoxelShape Shape = NacreCraft.Registry.Block.Column(6.0, 0.0, 6.0);

    //PottedByContentPath maps the content block registry path to the potted block registry name
    //maps to vanilla POTTED_BY_CONTENT, built from constructed pot blocks so early Blocks static initialization stays lazy
    private static readonly Dictionary<string, string> PottedByContentPath = new(StringComparer.Ordinal);

    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the potted content block, maps to vanilla FlowerPotBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of2<FlowerPotBlock, RegBlock, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("potted").ForGetter<FlowerPotBlock, RegBlock>(b => b.GetPotted()),
            BlockCodecs.PropertiesField<FlowerPotBlock>(),
            (potted, _) => new FlowerPotBlock(NameForPotted(potted), potted)));

    private readonly string _name;
    private readonly string _pottedPath;
    private readonly RegBlock? _pottedBlock;

    public FlowerPotBlock(string name) : this(name, InferPottedPath(name)) { }

    public FlowerPotBlock(string name, string pottedPath)
    {
        _name = name;
        _pottedPath = string.IsNullOrEmpty(pottedPath) ? "air" : pottedPath;
        if (_pottedPath != "air") PottedByContentPath[_pottedPath] = name;
    }

    public FlowerPotBlock(string name, RegBlock potted)
    {
        _name = name;
        _pottedBlock = potted;
        _pottedPath = potted.Id.Path;
        if (_pottedPath != "air") PottedByContentPath[_pottedPath] = name;
    }

    //NameForPotted rebuilds the canonical potted block registry name for a decoded content block
    private static string NameForPotted(RegBlock potted)
    {
        var path = potted.Id.Path;
        if (path == "air") return "flower_pot";
        return path switch
        {
            "azalea" => "potted_azalea_bush",
            "flowering_azalea" => "potted_flowering_azalea_bush",
            _ => "potted_" + path,
        };
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //InferPottedPath derives the content block path from a potted registry name; the empty pot maps to air
    private static string InferPottedPath(string name)
    {
        if (name == "flower_pot") return "air";
        if (!name.StartsWith("potted_", StringComparison.Ordinal)) return "air";
        var content = name.Substring("potted_".Length);
        return content switch
        {
            "azalea_bush" => "azalea",
            "flowering_azalea_bush" => "flowering_azalea",
            _ => content,
        };
    }

    //Flower pots do not occlude light and are destroyed by pistons, maps to vanilla Properties
    public override bool CanOcclude => false;

    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    public override VoxelShape GetShape(BlockState state, BlockGetter level, BlockPos pos, CollisionContext context)
        => Shape;

    //CanSurvive the block below must have a sturdy upward face, matching the flower pot survival rule
    public override bool CanSurvive(IBlockReader level, BlockPos pos, BlockState state)
    {
        var belowPos = pos.Offset(Direction.Down);
        return level.GetBlockState(belowPos) is { } below
               && below.Owner is BlockBehaviour behaviour
               && behaviour.IsFaceSturdy(level, belowPos, below, Direction.Up);
    }

    //UpdateShape drops the pot when the below support disappears, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        if (directionToNeighbour == Direction.Down && !CanSurvive(level, pos, state))
            return Blocks.AIR.DefaultBlockState;
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //UseOn inserts a potted plant from a held block item into an empty pot, or pops the contents with an empty hand
    //maps to vanilla useItemOn and useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face,
        InteractionHand hand)
    {
        var held = player.GetItemInHand(hand);
        if (!held.IsEmpty())
        {
            if (held.GetItem() is not BlockItem blockItem) return false;
            if (!PottedByContentPath.TryGetValue(blockItem.PlacedBlock.Id.Path, out var pottedPath)) return false;
            if (!IsEmpty) return true;
            var pottedState = Blocks.GetState(pottedPath);
            if (pottedState.IsAir) return false;
            level.SetBlock(pos, pottedState, BlockUpdateFlags.All);
            level.GameEvent(player, GameEvent.BlockChange, pos);
            if (player.GameType != NacreCraft.Game.World.Level.GameType.Creative)
            {
                held.Shrink(1);
                player.ContainerMenu?.SendAllDataToRemote();
            }
            return true;
        }
        if (IsEmpty) return true;
        var pottedBlock = GetPotted();
        var item = NacreCraft.Game.World.Items.Items.ItemForBlock(pottedBlock);
        if (item is not null && !ReferenceEquals(item, NacreCraft.Game.World.Items.Items.AIR))
        {
            var stack = new ItemStack(item.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
            if (!player.AddItem(stack)) player.Drop(stack, false, false);
        }
        level.SetBlock(pos, Blocks.GetState("flower_pot"), BlockUpdateFlags.All);
        level.GameEvent(player, GameEvent.BlockChange, pos);
        return true;
    }

    //GetPotted the content block this pot holds, maps to vanilla getPotted
    public NacreCraft.Registry.Block GetPotted() => _pottedBlock ?? Blocks.GetBlock(_pottedPath);

    //IsEmpty whether this is the empty flower pot, maps to vanilla isEmpty
    private bool IsEmpty => _pottedPath == "air";

    //Flower pots block pathfinding, maps to vanilla isPathfindable
    public override bool IsPathfindable(BlockState state, PathComputationType type) => false;

    //RandomTicks only potted eyeblossoms react to the day cycle, maps to vanilla isRandomlyTicking
    public override bool RandomTicks => _pottedPath is "open_eyeblossom" or "closed_eyeblossom";

    //RandomTick flips a potted eyeblossom to match the day cycle, plays the switch sound and spawns trail particles
    //maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (!RandomTicks) return;
        var isOpen = _pottedPath == "open_eyeblossom";
        var shouldBeOpen = EyeblossomBlock.IsOpenTime(level, pos, isOpen);
        if (isOpen == shouldBeOpen) return;
        level.SetBlock(pos, Opposite(state), BlockUpdateFlags.All);
        var newType = EyeblossomBlock.FromBoolean(isOpen);
        newType = EyeblossomBlock.Transform(newType);
        EyeblossomBlock.SpawnTransformParticle(level, pos, random, newType);
        level.PlaySound(EyeblossomBlock.LongSwitchSound(newType), SoundSource.Blocks, pos, 1.0f, 1.0f);
    }

    //Opposite maps open and closed potted eyeblossom states to each other, maps to vanilla opposite
    public BlockState Opposite(BlockState state)
    {
        if (state.Owner is not FlowerPotBlock pot) return state;
        if (pot._pottedPath == "open_eyeblossom") return Blocks.GetState("potted_closed_eyeblossom");
        if (pot._pottedPath == "closed_eyeblossom") return Blocks.GetState("potted_open_eyeblossom");
        return state;
    }
}
