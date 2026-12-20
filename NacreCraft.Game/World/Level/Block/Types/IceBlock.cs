using NacreCraft.Game.Server;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//IceBlock ice block, maps to vanilla net.minecraft.world.level.block.IceBlock
//Melts into water under block light above 11 minus its light dampening; breaking it leaves water when the block below blocks motion or holds a liquid
public class IceBlock : HalfTransparentBlock
{
    //_pendingMelt* carries the melt decision from PlayerDestroy to Destroy across NC's break flow
    //NC calls PlayerDestroy before clearing the block to air, then calls Destroy after; vanilla removes the block first and then calls playerDestroy
    //The pending record lets Destroy re-apply the water that the following set-air overwrote, and is cleared once consumed
    [ThreadStatic] private static bool _pendingMeltValid;
    [ThreadStatic] private static ServerLevel? _pendingMeltLevel;
    [ThreadStatic] private static BlockPos _pendingMeltPos;
    [ThreadStatic] private static bool _pendingMelt;

    public IceBlock(string name) : base(name) { }

    //RandomTicks ice melts through random ticks, maps to vanilla randomTicks()
    public override bool RandomTicks => true;

    //DestroySpeed ice hardness 0.5, maps to vanilla strength(0.5f)
    public override float DestroySpeed => 0.5f;

    //Friction ice is slippery with friction 0.98, maps to vanilla friction(0.98f)
    public override float Friction => 0.98f;

    //MeltsInto the block state ice turns into when melted, maps to vanilla meltsInto
    public static BlockState MeltsInto() => Blocks.WATER.DefaultBlockState;

    //WaterEvaporates whether water evaporates in the level dimension, maps to EnvironmentAttributes.WATER_EVAPORATES
    //NC has no environment attribute registry entry for it yet; vanilla sets it true for the nether only
    protected static bool WaterEvaporates(ServerLevel level)
        => level.Dimension == LevelKeys.NETHER.Identifier;

    //RandomTick melts ice exposed to bright block light, maps to vanilla randomTick
    public override void RandomTick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
    {
        if (level.GetLightValue(LightLayer.Block, pos) > 11 - state.GetLightDampening())
            Melt(state, level, pos);
    }

    //PlayerDestroy leaves water behind when the ice breaks unless the tool prevents ice melting, maps to vanilla playerDestroy
    //The vanilla tool check reads the enchantment tag that marks silk touch; NC's PlayerDestroy carries the player instead of the tool, so the main hand is read
    public override void PlayerDestroy(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state)
    {
        base.PlayerDestroy(level, player, pos, state);
        if (PreventsIceMelting(player.MainHandItem))
        {
            ClearPendingMelt();
            return;
        }
        if (WaterEvaporates(level))
        {
            level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 3);
            ClearPendingMelt();
            return;
        }
        var belowPos = pos.Offset(Direction.Down);
        var melt = level.GetBlockState(belowPos) is { } belowState
            && (BlocksMotion(belowState) || !belowState.FluidState.IsEmpty);
        SetPendingMelt(level, pos, melt);
        if (melt) level.SetBlock(pos, MeltsInto(), 3);
    }

    //Destroy re-applies the melt decision after NC's break flow has set the cell to air, maps to the setBlockAndUpdate in vanilla playerDestroy
    public override void Destroy(ServerLevel level, BlockPos pos, BlockState state)
    {
        if (!_pendingMeltValid || !ReferenceEquals(_pendingMeltLevel, level) || _pendingMeltPos != pos) return;
        var melt = _pendingMelt;
        ClearPendingMelt();
        if (melt) level.SetBlock(pos, MeltsInto(), 3);
    }

    //Melt turns ice into water or removes it when water evaporates, maps to vanilla melt
    protected void Melt(BlockState state, ServerLevel level, BlockPos pos)
    {
        if (WaterEvaporates(level))
        {
            level.SetBlock(pos, Blocks.AIR.DefaultBlockState, 3);
            return;
        }
        var water = MeltsInto();
        level.SetBlock(pos, water, 3);
        level.NeighborChanged(pos, water.Owner);
    }

    //PreventsIceMelting whether the tool carries an enchantment tagged prevents_ice_melting, maps to EnchantmentHelper.hasTag(PREVENTS_ICE_MELTING)
    private static bool PreventsIceMelting(ItemStack tool)
    {
        if (tool.IsEmpty()) return false;
        foreach (var enchantment in EnchantmentHelper.GetEnchantmentsForCrafting(tool).EntrySet.Keys)
        {
            if (enchantment.Is(EnchantmentTags.PREVENTS_ICE_MELTING)
                || enchantment.UnwrapKey()?.Identifier.Path == "silk_touch")
                return true;
        }
        return false;
    }

    //BlocksMotion whether the state stops entities, maps to vanilla BlockState.blocksMotion
    //NC's block properties carry no legacySolid flag; a non-air block with collision counts, matching the vanilla default minus cobweb and bamboo sapling
    private static bool BlocksMotion(BlockState state)
        => state.Owner is BlockBehaviour behaviour && !state.Owner.IsAir && behaviour.HasCollision
           && state.Owner.Id.Path is not ("cobweb" or "bamboo_sapling");

    private static void SetPendingMelt(ServerLevel level, BlockPos pos, bool melt)
    {
        _pendingMeltValid = true;
        _pendingMeltLevel = level;
        _pendingMeltPos = pos;
        _pendingMelt = melt;
    }

    private static void ClearPendingMelt()
    {
        _pendingMeltValid = false;
        _pendingMeltLevel = null;
    }
}
