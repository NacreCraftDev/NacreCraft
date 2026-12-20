using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using Direction = NacreCraft.Primitives.Direction;
using StateDirection = NacreCraft.Registry.Enums.Direction;

namespace NacreCraft.Game.World.Level.Block;

//CarvedPumpkinBlock carved pumpkin, maps to vanilla net.minecraft.world.level.block.CarvedPumpkinBlock
//Placing one in a snow, iron or copper golem pattern spawns the golem and consumes the blocks; a copper pattern turns the copper into a chest
public class CarvedPumpkinBlock : HorizontalDirectionalBlock
{
    //FACING horizontal facing, maps to vanilla CarvedPumpkinBlock.FACING
    public static readonly EnumProperty<StateDirection> FACING = BlockStateProperties.HorizontalFacing;

    //COPPER block tag used by the copper golem pattern, maps to vanilla BlockTags.COPPER
    private static readonly TagKey<NacreCraft.Registry.Block> CopperTag =
        TagKey<NacreCraft.Registry.Block>.Create(Registries.BLOCK, Identifier.WithDefaultNamespace("copper"));

    private readonly string _name;

    public CarvedPumpkinBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla carved pumpkin hardness 1
    public override float DestroySpeed => 1f;

    //Vanilla carved pumpkin default state is FACING=north
    protected override BlockState CreateDefaultState()
        => StateDefinition.PossibleStates[0].SetValue(FACING, StateDirection.north);

    //OnPlace checks for a golem pattern when a new carved pumpkin lands, maps to vanilla onPlace
    public override void OnPlace(ServerLevel level, BlockPos pos, BlockState state, BlockState oldState,
        bool movedByPiston)
    {
        base.OnPlace(level, pos, state, oldState, movedByPiston);
        if (ReferenceEquals(oldState.Owner, state.Owner)) return;
        TrySpawnGolem(level, pos);
    }

    //CanSpawnGolem whether a snow, iron or copper golem pattern sits under this pumpkin, maps to vanilla canSpawnGolem
    public bool CanSpawnGolem(ServerLevel level, BlockPos topPos)
        => FindSnowMatch(level, topPos) is not null
           || FindIronMatch(level, topPos) is not null
           || FindCopperMatch(level, topPos) is not null;

    //PatternMatch the cells and spawn position of one matched golem pattern
    public sealed record PatternMatch(List<BlockPos> Cells, BlockPos SpawnPos, List<BlockPos> PatternCells);

    //TrySpawnGolem tests the snow, iron and copper patterns in vanilla order, maps to vanilla trySpawnGolem
    private void TrySpawnGolem(ServerLevel level, BlockPos topPos)
    {
        if (FindSnowMatch(level, topPos) is { } snowMatch && TrySpawnGolemEntity(level, snowMatch, "snow_golem"))
            return;
        if (FindIronMatch(level, topPos) is { } ironMatch && TrySpawnGolemEntity(level, ironMatch, "iron_golem"))
            return;
        if (FindCopperMatch(level, topPos) is { } copperMatch
            && TrySpawnGolemEntity(level, copperMatch, "copper_golem"))
        {
            ReplaceCopperBlockWithChest(level, copperMatch, topPos);
        }
    }

    //TrySpawnGolemEntity creates the entity type when registered, clears the pattern and places the golem
    //EntityTypes does not register the golem types yet; the pattern is still detected and the spawn is skipped when absent
    private bool TrySpawnGolemEntity(ServerLevel level, PatternMatch match, string entityTypePath)
    {
        var type = BuiltInRegistries.ENTITY_TYPE.GetValue(Identifier.WithDefaultNamespace(entityTypePath));
        if (type is null) return false;
        if (type.Create(level) is not { } golem) return false;
        ClearPatternBlocks(level, match.PatternCells);
        golem.Pos = new Vec3(match.SpawnPos.X + 0.5, match.SpawnPos.Y + 0.05, match.SpawnPos.Z + 0.5);
        if (golem is Mob mob) mob.FinalizeSpawn(level, EntitySpawnReason.TRIGGERED, null);
        if (!level.AddEntity(golem)) return false;
        UpdatePatternBlocks(level, match.PatternCells);
        return true;
    }

    //FindSnowMatch matches the 1x3 snow golem column: pumpkin, snow, snow, maps to vanilla snow golem pattern
    private static PatternMatch? FindSnowMatch(ServerLevel level, BlockPos topPos)
    {
        if (!IsPumpkin(level.GetBlockState(topPos))) return null;
        var snow1 = topPos.Offset(Direction.Down);
        var snow2 = snow1.Offset(Direction.Down);
        if (!IsBlock(level.GetBlockState(snow1), "snow_block")
            || !IsBlock(level.GetBlockState(snow2), "snow_block")) return null;
        var cells = new List<BlockPos> { topPos, snow1, snow2 };
        return new PatternMatch(cells, snow2, cells);
    }

    //FindIronMatch matches the 3x3 iron golem pattern around the pumpkin in both horizontal orientations
    private static PatternMatch? FindIronMatch(ServerLevel level, BlockPos topPos)
    {
        if (!IsPumpkin(level.GetBlockState(topPos))) return null;
        foreach (var axis in new[] { Direction.Axis.X, Direction.Axis.Z })
        {
            var sideOffset = axis == Direction.Axis.X ? Direction.East : Direction.South;
            if (!IronPatternValid(level, topPos, sideOffset)) continue;
            var patternCells = BuildIronCells(topPos, sideOffset);
            return new PatternMatch(patternCells, topPos.Offset(0, -2, 0), patternCells);
        }
        return null;
    }

    private static List<BlockPos> BuildIronCells(BlockPos topPos, Direction sideOffset)
    {
        var cells = new List<BlockPos>();
        for (var y = 0; y < 3; y++)
            for (var x = -1; x <= 1; x++)
                cells.Add(topPos.Offset(0, -y, 0).Offset(sideOffset.StepX * x, 0, sideOffset.StepZ * x));
        return cells;
    }

    private static bool IronPatternValid(ServerLevel level, BlockPos topPos, Direction sideOffset)
    {
        for (var y = 0; y < 3; y++)
        {
            for (var x = -1; x <= 1; x++)
            {
                var cell = topPos.Offset(0, -y, 0).Offset(sideOffset.StepX * x, 0, sideOffset.StepZ * x);
                var state = level.GetBlockState(cell);
                if (y == 0)
                {
                    if (x == 0) { if (!IsPumpkin(state)) return false; }
                    else if (state is not { IsAir: true }) return false;
                }
                else if (y == 1)
                {
                    if (!IsBlock(state, "iron_block")) return false;
                }
                else
                {
                    if (x == 0) { if (!IsBlock(state, "iron_block")) return false; }
                    else if (state is not { IsAir: true }) return false;
                }
            }
        }
        return true;
    }

    //FindCopperMatch matches the 1x2 copper golem pattern: pumpkin over a copper block, maps to vanilla copper golem pattern
    private static PatternMatch? FindCopperMatch(ServerLevel level, BlockPos topPos)
    {
        if (!IsPumpkin(level.GetBlockState(topPos))) return null;
        var copperPos = topPos.Offset(Direction.Down);
        if (!IsCopper(level.GetBlockState(copperPos))) return null;
        var cells = new List<BlockPos> { topPos, copperPos };
        return new PatternMatch(cells, topPos, cells);
    }

    private static bool IsPumpkin(BlockState? state)
        => state is { } s && (s.Owner.Id.Path == "carved_pumpkin" || s.Owner.Id.Path == "jack_o_lantern");

    private static bool IsBlock(BlockState? state, string path)
        => state is { } s && s.Owner.Id.Path == path;

    private static bool IsCopper(BlockState? state)
        => state is { } s && (s.Is(CopperTag) || IsCopperPath(s.Owner.Id.Path));

    private static bool IsCopperPath(string path)
        => path is "copper_block" or "exposed_copper" or "weathered_copper" or "oxidized_copper"
            or "waxed_copper_block" or "waxed_exposed_copper" or "waxed_weathered_copper"
            or "waxed_oxidized_copper" or "cut_copper" or "exposed_cut_copper" or "weathered_cut_copper"
            or "oxidized_cut_copper" or "waxed_cut_copper" or "waxed_exposed_cut_copper"
            or "waxed_weathered_cut_copper" or "waxed_oxidized_cut_copper";

    //ClearPatternBlocks replaces every pattern cell with air and emits the block break event, maps to vanilla clearPatternBlocks
    public static void ClearPatternBlocks(ServerLevel level, IEnumerable<BlockPos> cells)
    {
        foreach (var pos in cells)
        {
            if (level.GetBlockState(pos) is not { } state) continue;
            level.SetBlock(pos, Blocks.AIR.DefaultBlockState, BlockUpdateFlags.Clients);
            level.LevelEvent(LevelEvent.ParticlesDestroyBlock, pos, state.Id);
        }
    }

    //UpdatePatternBlocks notifies all six neighbors of every pattern cell, maps to vanilla updatePatternBlocks
    public static void UpdatePatternBlocks(ServerLevel level, IEnumerable<BlockPos> cells)
    {
        var air = Blocks.AIR;
        foreach (var pos in cells)
            level.UpdateNeighborsAt(pos, air);
    }

    //ReplaceCopperBlockWithChest turns the copper block of a copper golem pattern into a matching copper chest, maps to vanilla replaceCopperBlockWithChest
    public void ReplaceCopperBlockWithChest(ServerLevel level, PatternMatch match, BlockPos topPos)
    {
        var copperPos = topPos.Offset(Direction.Down);
        var copperState = level.GetBlockState(copperPos);
        if (copperState is not { } copper) return;
        var chestName = CopperChestName(copper.Owner.Id.Path);
        if (chestName is null) return;
        var facing = level.GetBlockState(topPos) is { } pumpkin && pumpkin.HasProperty(FACING)
            ? pumpkin.GetValue(FACING)
            : StateDirection.north;
        var chestState = Blocks.GetState(chestName)
            .SetValue(BlockStateProperties.HorizontalFacing, facing);
        level.SetBlock(copperPos, chestState, BlockUpdateFlags.Clients);
    }

    //CopperChestName maps a copper block id to the matching copper chest id, maps to vanilla CopperChestBlock.getFromCopperBlock
    private static string? CopperChestName(string copperPath)
    {
        var waxed = copperPath.StartsWith("waxed_", StringComparison.Ordinal);
        var basePath = waxed ? copperPath["waxed_".Length..] : copperPath;
        var age = basePath switch
        {
            "copper_block" or "cut_copper" => "",
            "exposed_copper" or "exposed_cut_copper" => "exposed_",
            "weathered_copper" or "weathered_cut_copper" => "weathered_",
            "oxidized_copper" or "oxidized_cut_copper" => "oxidized_",
            _ => null,
        };
        if (age is null) return null;
        return (waxed ? "waxed_" : "") + age + "copper_chest";
    }
}
