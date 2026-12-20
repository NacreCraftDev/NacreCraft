using NacreCraft.Codec;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//SandBlock sand block, maps to vanilla net.minecraft.world.level.block.SandBlock
//A colored falling block (sand and red sand) that additionally plays ambient desert sand sounds
public class SandBlock : ColoredFallingBlock
{
    //CODEC sand codec carrying the falling dust color, maps to vanilla SandBlock.CODEC
    public static readonly MapCodec<NacreCraft.Registry.Block> CODEC =
        BlockCodecs.Wrap(RecordCodecBuilder.Of2<SandBlock, int, BlockPropertiesUnit>(
            BlockCodecs.ColorRgbaCodec.FieldOf("falling_dust_color")
                .ForGetter((SandBlock block) => block.DustColor),
            BlockCodecs.PropertiesField<SandBlock>(),
            (fallingDustColor, _) => new SandBlock("sand", fallingDustColor)));

    //Vanilla ambient idle sound id, maps to SoundEvents.SAND_IDLE
    private static readonly SoundEvent SandIdleSound = new(Identifier.WithDefaultNamespace("block.sand.idle"));

    //Local tag key matching the vanilla triggers_ambient_desert_sand_block_sounds tag
    private static readonly TagKey<RegBlock> TriggersAmbientDesertSandBlockSounds =
        TagKey<RegBlock>.Create(Registries.BLOCK,
            Identifier.WithDefaultNamespace("triggers_ambient_desert_sand_block_sounds"));

    private static readonly Direction[] HorizontalDirections =
    {
        Direction.North, Direction.East, Direction.South, Direction.West,
    };

    public SandBlock(string name) : base(name) { }

    public SandBlock(string name, int dustColor) : base(name, dustColor) { }

    //AnimateTick keeps the falling dust particles and plays ambient sand sounds, maps to vanilla animateTick
    public override void AnimateTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        base.AnimateTick(level, pos, state, random);
        PlayAmbientSandSounds(level, pos, random);
    }

    //PlayAmbientSandSounds plays an idle sand sound under an open sky, maps to AmbientDesertBlockSoundsPlayer.playAmbientSandSounds
    private static void PlayAmbientSandSounds(ServerLevel level, BlockPos pos, RandomSource random)
    {
        if (level.GetBlockState(pos.Offset(Direction.Up)) is not { IsAir: true }) return;
        if (random.NextInt(2100) != 0 || !ShouldPlayAmbientSandSound(level, pos)) return;
        level.PlaySound(SandIdleSound, SoundSource.Ambient, pos, 1.0f, 1.0f);
    }

    //ShouldPlayAmbientSandSound checks surrounding columns for triggering sand blocks, maps to vanilla shouldPlayAmbientSandSound
    private static bool ShouldPlayAmbientSandSound(ServerLevel level, BlockPos pos)
    {
        var matchingBlocksFound = 0;
        var sidesChecked = 0;
        foreach (var direction in HorizontalDirections)
        {
            var checkPos = pos.Offset(direction.StepX * 8, 0, direction.StepZ * 8);
            if (ColumnContainsTriggeringBlock(level, checkPos.X, checkPos.Y, checkPos.Z)
                && matchingBlocksFound++ >= 3)
                return true;
            sidesChecked++;
            var potentialMatches = (4 - sidesChecked) + matchingBlocksFound;
            if (potentialMatches < 3) return false;
        }
        return false;
    }

    //ColumnContainsTriggeringBlock scans one column near its top for triggering sand blocks, maps to vanilla columnContainsTriggeringBlock
    private static bool ColumnContainsTriggeringBlock(ServerLevel level, int x, int y, int z)
    {
        var surfaceY = level.GetHeight(Heightmap.Types.WorldSurface, x, z) - 1;
        if (Math.Abs(surfaceY - y) <= 5)
        {
            var above = level.GetBlockState(new BlockPos(x, surfaceY + 1, z));
            var atSurface = level.GetBlockState(new BlockPos(x, surfaceY, z));
            return above is { IsAir: true }
                && atSurface is { } surfaceState
                && CanTriggerAmbientDesertSandSounds(surfaceState);
        }
        var aboveState = level.GetBlockState(new BlockPos(x, y + 6, z)) ?? Blocks.AIR.DefaultBlockState;
        for (var i = 0; i < 10; i++)
        {
            var currentState = level.GetBlockState(new BlockPos(x, y + 5 - i, z)) ?? Blocks.AIR.DefaultBlockState;
            if (aboveState.IsAir && CanTriggerAmbientDesertSandSounds(currentState)) return true;
            aboveState = currentState;
        }
        return false;
    }

    //CanTriggerAmbientDesertSandSounds whether the state is tagged as a desert sand sound trigger, maps to vanilla same-named method
    private static bool CanTriggerAmbientDesertSandSounds(BlockState state)
        => state.Is(TriggersAmbientDesertSandBlockSounds)
           || state.Owner.Id.Path is "sand" or "red_sand";
}
