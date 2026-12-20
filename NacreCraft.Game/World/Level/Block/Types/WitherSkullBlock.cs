using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using Direction = NacreCraft.Primitives.Direction;
using RegBlock = NacreCraft.Registry.Block;

namespace NacreCraft.Game.World.Level.Block;

//WitherSkullBlock a wither skeleton skull that summons the wither boss when placed on the T-shaped soul sand base, maps to vanilla net.minecraft.world.level.block.WitherSkullBlock
//Also used by WitherWallSkullBlock through the shared CheckSpawn helper; NC does not register a WitherBoss entity yet
public class WitherSkullBlock : SkullBlock
{
    //WitherSummonBaseBlocksTag the block tag accepted for the arms of the soul sand base, maps to vanilla BlockTags.WITHER_SUMMON_BASE_BLOCKS
    public static readonly TagKey<RegBlock> WitherSummonBaseBlocksTag = TagKey<RegBlock>.Create(Registries.BLOCK,
        Identifier.WithDefaultNamespace("wither_summon_base_blocks"));

    public WitherSkullBlock(string name) : base(name, SkullBlock.Types.wither_skeleton) { }

    //SetPlacedBy checks for a complete wither structure after placement, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
        => CheckSpawn(level, pos);

    //CheckSpawn detects the full wither pattern and spawns the boss when its entity type is registered, maps to vanilla checkSpawn
    public static void CheckSpawn(ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockState(pos) is not { } state || !IsWitherSkull(state)) return;
        if (pos.Y < level.MinBuildHeight || IsPeaceful(level)) return;
        if (!TryFindPattern(level, pos, true, out var match)) return;

        //NC has no WitherBoss entity yet; degrade cleanly by doing nothing when the entity type is absent
        var witherType = BuiltInRegistries.ENTITY_TYPE.GetValue(Identifier.WithDefaultNamespace("wither"));
        if (witherType?.Create(level) is not { } wither) return;

        ClearPatternBlocks(level, match);
        var spawnPos = match.SpawnPos;
        var yRot = match.Forwards.AxisValue == Direction.Axis.X ? 0.0f : 90.0f;
        wither.SnapTo(spawnPos.X + 0.5, spawnPos.Y + 0.55, spawnPos.Z + 0.5, yRot, 0.0f);
        level.AddEntity(wither);
        UpdatePatternBlocks(level, match);
    }

    //CanSpawnMob whether the base structure only (without skulls) would allow spawning, maps to vanilla canSpawnMob
    public static bool CanSpawnMob(ServerLevel level, BlockPos pos)
    {
        if (pos.Y < level.MinBuildHeight + 2) return false;
        if (IsPeaceful(level)) return false;
        return TryFindPattern(level, pos, false, out _);
    }

    //CanSpawnMob item form only accepts the wither skeleton skull item, maps to vanilla canSpawnMob(Level, BlockPos, ItemStack)
    public static bool CanSpawnMob(ServerLevel level, BlockPos pos, ItemStack itemStack)
        => !itemStack.IsEmpty() && itemStack.GetItem().Id.Path == "wither_skeleton_skull"
            && CanSpawnMob(level, pos);

    private static bool IsPeaceful(ServerLevel level)
    {
        var difficulty = NacreCraft.Game.World.Level.Difficulty.ByName(level.DifficultyName)
            ?? NacreCraft.Game.World.Level.Difficulty.Normal;
        return ReferenceEquals(difficulty, NacreCraft.Game.World.Level.Difficulty.Peaceful);
    }

    private static bool IsWitherSkull(BlockState state)
        => state.Owner.Id.Path is "wither_skeleton_skull" or "wither_skeleton_wall_skull"
            || state.Owner is WitherSkullBlock or WitherWallSkullBlock;

    private static bool IsBaseBlock(BlockState state)
        => state.Is(WitherSummonBaseBlocksTag)
            || state.Owner.Id.Path is "soul_sand" or "soul_soil";

    //TryFindPattern scans the 3x3x3 cube from origin for the 3x3x1 wither pattern in any orientation, maps to BlockPattern.find
    private static bool TryFindPattern(ServerLevel level, BlockPos origin, bool requireSkulls,
        out WitherPatternMatch match)
    {
        for (var dx = 0; dx < 3; dx++)
        for (var dy = 0; dy < 3; dy++)
        for (var dz = 0; dz < 3; dz++)
        {
            var testPos = origin.Offset(dx, dy, dz);
            foreach (var forwards in Direction.Values)
            foreach (var up in Direction.Values)
            {
                if (up == forwards || up == forwards.Opposite) continue;
                if (MatchesAt(level, testPos, forwards, up, requireSkulls, out var cells, out var spawnPos))
                {
                    match = new WitherPatternMatch(testPos, forwards, up, spawnPos, cells);
                    return true;
                }
            }
        }
        match = default;
        return false;
    }

    //MatchesAt checks one oriented pattern placement, maps to BlockPattern.matches
    private static bool MatchesAt(ServerLevel level, BlockPos frontTopLeft, Direction forwards, Direction up,
        bool requireSkulls, out List<BlockPos> cells, out BlockPos spawnPos)
    {
        //right = forwards x up, the same cross product BlockPattern.translateAndRotate uses
        var fx = forwards.StepX;
        var fy = forwards.StepY;
        var fz = forwards.StepZ;
        var ux = up.StepX;
        var uy = up.StepY;
        var uz = up.StepZ;
        var rx = fy * uz - fz * uy;
        var ry = fz * ux - fx * uz;
        var rz = fx * uy - fy * ux;

        var list = new List<BlockPos>(9);
        var top = 0;
        for (var x = 0; x < 3; x++)
        for (var down = 0; down < 3; down++)
        {
            var cell = new BlockPos(
                frontTopLeft.X + ux * -down + rx * x,
                frontTopLeft.Y + uy * -down + ry * x,
                frontTopLeft.Z + uz * -down + rz * x);
            list.Add(cell);
            if (level.GetBlockState(cell) is not { } state)
            {
                cells = list;
                spawnPos = default;
                return false;
            }
            var ok = down switch
            {
                0 => !requireSkulls || IsWitherSkull(state),
                1 => IsBaseBlock(state),
                _ => x == 1 ? IsBaseBlock(state) : state.Owner.IsAir,
            };
            if (!ok)
            {
                cells = list;
                spawnPos = default;
                return false;
            }
            if (down == 2 && x == 1) top = list.Count - 1;
        }
        cells = list;
        spawnPos = list[top];
        return true;
    }

    //ClearPatternBlocks removes the nine matched cells and emits break particles, maps to CarvedPumpkinBlock.clearPatternBlocks
    private static void ClearPatternBlocks(ServerLevel level, WitherPatternMatch match)
    {
        foreach (var cell in match.Cells)
        {
            var oldState = level.GetBlockState(cell);
            level.SetBlock(cell, Blocks.AIR.DefaultBlockState, BlockUpdateFlags.Clients);
            if (oldState is { } state) level.LevelEvent(2001, cell, state.Id);
        }
    }

    //UpdatePatternBlocks notifies neighbors after the structure is cleared, maps to CarvedPumpkinBlock.updatePatternBlocks
    private static void UpdatePatternBlocks(ServerLevel level, WitherPatternMatch match)
    {
        foreach (var cell in match.Cells) level.UpdateNeighborsAt(cell, Blocks.AIR);
    }

    private readonly record struct WitherPatternMatch(BlockPos FrontTopLeft, Direction Forwards, Direction Up,
        BlockPos SpawnPos, List<BlockPos> Cells);
}
