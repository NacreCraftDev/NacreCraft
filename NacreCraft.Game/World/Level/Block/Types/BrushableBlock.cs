using NacreCraft.Codec;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//BrushableBlock suspicious sand and suspicious gravel, maps to vanilla net.minecraft.world.level.block.BrushableBlock
//Stores a hidden item, is brushed over time and falls like sand when unsupported
public class BrushableBlock : BaseEntityBlock, Fallable
{
    //DustedProperty brushing progress 0..3, maps to vanilla DUSTED
    public static readonly IntegerProperty DustedProperty = new("dusted", 0, 3);

    //FallTickDelay ticks between placement and the first support check, maps to vanilla TICK_DELAY
    public const int TickDelay = 2;

    //BlockRefCodec resolves blocks by registry key, maps to BuiltInRegistries.BLOCK.byNameCodec
    private static readonly Codec<RegBlock> BlockRefCodec = BlockCodecs.BlockKeyCodec.ComapFlatMap(
        key => BuiltInRegistries.BLOCK.GetValue(key) is { } block
            ? DataResult<RegBlock>.Success(block)
            : DataResult<RegBlock>.Error(() => $"Unknown block: {key.Identifier}"),
        block => BuiltInRegistries.BLOCK.GetResourceKey(block)
            ?? ResourceKey<RegBlock>.Create(Registries.BLOCK, block.Id));

    //CODEC block type codec carrying the revealed block and brush sounds, maps to vanilla BrushableBlock.CODEC
    public static readonly MapCodec<RegBlock> CODEC = BlockCodecs.Wrap(
        RecordCodecBuilder.Of4<BrushableBlock, RegBlock, SoundEvent, SoundEvent, BlockPropertiesUnit>(
            BlockRefCodec.FieldOf("turns_into").ForGetter<BrushableBlock, RegBlock>(b => b.GetTurnsInto()),
            BlockCodecs.SoundEventCodec.FieldOf("brush_sound")
                .ForGetter<BrushableBlock, SoundEvent>(b => b._brushSound),
            BlockCodecs.SoundEventCodec.FieldOf("brush_completed_sound")
                .ForGetter<BrushableBlock, SoundEvent>(b => b._brushCompletedSound),
            BlockCodecs.PropertiesField<BrushableBlock>(),
            (turnsInto, brushSound, brushCompletedSound, _) =>
                new BrushableBlock("brushable", turnsInto, brushSound, brushCompletedSound)));

    private readonly string _name;
    private readonly NacreCraft.Registry.Block? _turnsInto;
    private readonly SoundEvent _brushSound;
    private readonly SoundEvent _brushCompletedSound;

    public BrushableBlock(string name) : base(name)
    {
        _name = name;
        var gravel = name == "suspicious_gravel";
        _turnsInto = null;
        //Vanilla Blocks.java passes the same brushing sound for both brush and completion
        _brushSound = new SoundEvent(Identifier.WithDefaultNamespace(gravel
            ? "item.brush.brushing.gravel"
            : "item.brush.brushing.sand"));
        _brushCompletedSound = _brushSound;
    }

    public BrushableBlock(string name, NacreCraft.Registry.Block turnsInto, SoundEvent brushSound,
        SoundEvent brushCompletedSound) : base(name)
    {
        _name = name;
        _turnsInto = turnsInto;
        _brushSound = brushSound;
        _brushCompletedSound = brushCompletedSound;
    }

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance suspicious block blast resistance 0.25, maps to vanilla strength(0.25f)
    public override float ExplosionResistance => 0.25f;

    //Properties states follow dusted in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["dusted"] = DustedProperty,
    };

    //Default state is undusted, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState().SetValue(DustedProperty, 0);

    //DestroySpeed suspicious block hardness 0.25, maps to vanilla strength(0.25f)
    public override float DestroySpeed => 0.25f;

    //Suspicious blocks are destroyed by pistons, maps to vanilla pushReaction(DESTROY)
    public override NacreCraft.Registry.Enums.PushReaction PushReaction =>
        NacreCraft.Registry.Enums.PushReaction.destroy;

    //GetTurnsInto the block revealed after brushing completes, maps to vanilla getTurnsInto
    public NacreCraft.Registry.Block GetTurnsInto()
        => _turnsInto ?? Blocks.GetBlock(_name == "suspicious_gravel" ? "gravel" : "sand");

    //GetBrushSound sound played while brushing, maps to vanilla getBrushSound
    public SoundEvent GetBrushSound() => _brushSound;

    //GetBrushCompletedSound sound played when brushing completes, maps to vanilla getBrushCompletedSound
    public SoundEvent GetBrushCompletedSound() => _brushCompletedSound;

    //NewBlockEntity creates the block entity holding the hidden item and brushing state, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new BrushableBlockEntity(pos);

    //OnPlace schedules the falling support check, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
        => level.ScheduleTick(pos, this, TickDelay);

    //UpdateShape reschedules the support check whenever a neighbor changes, maps to vanilla updateShape
    public override BlockState UpdateShape(ServerLevel level, BlockPos pos, BlockState state,
        Direction directionToNeighbour, BlockPos neighbourPos, BlockState neighbourState)
    {
        level.ScheduleTick(pos, this, TickDelay);
        return base.UpdateShape(level, pos, state, directionToNeighbour, neighbourPos, neighbourState);
    }

    //Tick checks whether the block should fall and turns into a falling block entity, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.GetBlockEntity<BrushableBlockEntity>(pos) is { } blockEntity) blockEntity.CheckReset(level);
        if (pos.Y < level.MinBuildHeight) return;
        var below = level.GetBlockState(pos.Offset(Direction.Down)) ?? Blocks.AIR.DefaultBlockState;
        if (!IsFree(below)) return;
        var entity = FallingBlockEntity.Fall(level, pos, state);
        entity.CancelDrop = true;
    }

    //OnBrokenAfterFall plays the block break effect at the falling entity's center, maps to vanilla onBrokenAfterFall
    public void OnBrokenAfterFall(ServerLevel level, BlockPos pos, FallingBlockEntity entity)
    {
        var center = entity.Pos.Add(0.0, entity.Height / 2.0, 0.0);
        var centerPos = new BlockPos(Mth.Floor(center.X), Mth.Floor(center.Y), Mth.Floor(center.Z));
        level.LevelEvent(LevelEvent.ParticlesDestroyBlock, centerPos, entity.BlockState.Id);
        level.GameEvent(entity, GameEvent.BlockDestroy, center);
    }

    //IsFree whether the cell below lets a falling block pass, maps to vanilla FallingBlock.isFree
    private static bool IsFree(BlockState state)
        => state.IsAir || state.Is(BlockTags.Fire) || !state.FluidState.IsEmpty
            || state.Owner is BlockBehaviour { CanBeReplaced: true };

}
