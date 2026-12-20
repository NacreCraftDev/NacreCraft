using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Ai.Memory;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using MemoryModuleType = NacreCraft.Game.World.Entity.Ai.Memory.MemoryModuleType;
using MemoryStatus = NacreCraft.Game.World.Entity.Ai.Memory.MemoryStatus;
using Villager = NacreCraft.Game.World.Entity.Npc.Villager.Villager;

namespace NacreCraft.Game.World.Entity.Ai.Behavior;

//WorkAtPoi makes a villager work at its job site, then restocks and plays the work sound
//Maps to vanilla net.minecraft.world.entity.ai.behavior.WorkAtPoi
public class WorkAtPoi : Behavior<Villager>
{
    private const int CheckCooldown = 300;
    private const double Distance = 1.73d;
    private long _lastCheck;

    public WorkAtPoi() : base(new Dictionary<MemoryModuleType, MemoryStatus>
    {
        [MemoryModuleType.JobSite] = MemoryStatus.ValuePresent,
        [MemoryModuleType.LookTarget] = MemoryStatus.Registered,
    }, 200)
    {
    }

    protected override bool CheckExtraStartConditionsTyped(ServerLevel level, Villager body)
    {
        var gameTime = level.GameTime;
        if (gameTime - _lastCheck < CheckCooldown || level.Random.NextInt(2) != 0) return false;
        _lastCheck = gameTime;
        var site = body.GetBrain().GetMemory(MemoryModuleType.JobSite);
        if (!site.IsPresent) return false;
        var target = site.Get();
        return Equals(target.DimensionKey, level.Dimension)
               && Vec3.AtCenterOf(target.Pos).CloserThan(body.Pos, Distance);
    }

    protected override void StartTyped(ServerLevel level, Villager body, long timestamp)
    {
        var brain = body.GetBrain();
        brain.SetMemory(MemoryModuleType.LastWorkedAtPoi, timestamp);
        if (brain.GetMemory(MemoryModuleType.JobSite) is { IsPresent: true } site)
            brain.SetMemory(MemoryModuleType.LookTarget, new BlockPosTracker(site.Get().Pos));
        body.PlayWorkSound();
        UseWorkstation(level, body);
        if (body.ShouldRestock(level)) body.Restock();
    }

    //UseWorkstation hook for job-site specific effects, overridden by the farmer composter behavior
    protected virtual void UseWorkstation(ServerLevel level, Villager body)
    {
    }

    protected override bool CanStillUseTyped(ServerLevel level, Villager body, long timestamp)
    {
        var site = body.GetBrain().GetMemory(MemoryModuleType.JobSite);
        if (!site.IsPresent) return false;
        var target = site.Get();
        return Equals(target.DimensionKey, level.Dimension)
               && Vec3.AtCenterOf(target.Pos).CloserThan(body.Pos, Distance);
    }
}

//WorkAtComposter the farmer work variant, composts seeds, extracts bone meal and bakes bread
//Maps to vanilla net.minecraft.world.entity.ai.behavior.WorkAtComposter
public sealed class WorkAtComposter : WorkAtPoi
{
    private static readonly string[] CompostableItems = { "wheat_seeds", "beetroot_seeds" };

    protected override void UseWorkstation(ServerLevel level, Villager body)
    {
        var site = body.GetBrain().GetMemory(MemoryModuleType.JobSite);
        if (!site.IsPresent) return;
        var jobSitePos = site.Get();
        var blockState = level.GetBlockState(jobSitePos.Pos);
        if (blockState is { } state && state.Is(Blocks.COMPOSTER))
        {
            MakeBread(level, body);
            CompostItems(level, body, jobSitePos.Pos, state);
        }
    }

    private static void CompostItems(ServerLevel level, Villager body, BlockPos pos, BlockState blockState)
    {
        var state = blockState;
        if (state.GetValue(BlockStateProperties.LevelComposter) == 8)
            state = Blocks.ComposterBlock.ExtractProduce(body, state, level, pos);
        var totalItemsToUse = 20;
        var itemsSeenSoFar = new int[CompostableItems.Length];
        var inventory = body.GetInventory();
        for (var i = inventory.Size - 1; i >= 0 && totalItemsToUse > 0; i--)
        {
            var itemStack = inventory.GetItem(i);
            if (itemStack.IsEmpty()) continue;
            var itemIndex = Array.IndexOf(CompostableItems, itemStack.GetItem().Id.Path);
            if (itemIndex == -1) continue;
            var stackSize = itemStack.GetCount();
            var totalItemCount = itemsSeenSoFar[itemIndex] + stackSize;
            itemsSeenSoFar[itemIndex] = totalItemCount;
            var itemsToUse = Math.Min(Math.Min(totalItemCount - 10, totalItemsToUse), stackSize);
            if (itemsToUse <= 0) continue;
            totalItemsToUse -= itemsToUse;
            for (var j = 0; j < itemsToUse; j++)
            {
                state = Blocks.ComposterBlock.InsertItem(body, state, level, itemStack, pos);
                if (state.GetValue(BlockStateProperties.LevelComposter) == 7)
                {
                    SpawnComposterFillEffects(level, blockState, pos, state);
                    return;
                }
            }
        }
        SpawnComposterFillEffects(level, blockState, pos, state);
    }

    private static void SpawnComposterFillEffects(ServerLevel level, BlockState blockState, BlockPos pos,
        BlockState newState)
        => level.LevelEvent(LevelEvent.ComposterFill, pos, newState != blockState ? 1 : 0);

    private static void MakeBread(ServerLevel level, Villager body)
    {
        var inventory = body.GetInventory();
        var breadItem = StackItem("bread");
        if (breadItem is null || StackItem("wheat") is not { } wheatItem) return;
        if (inventory.CountItem(breadItem) > 36) return;
        var wheatCount = inventory.CountItem(wheatItem);
        var breadToMake = Math.Min(3, wheatCount / 3);
        if (breadToMake == 0) return;
        inventory.RemoveItemType(wheatItem, breadToMake * 3);
        var bread = new ItemStack(breadItem.BuiltInRegistryHolder, breadToMake, DataComponentPatch.Empty);
        var leftover = inventory.AddItem(bread);
        if (!leftover.IsEmpty()) body.SpawnAtLocation(level, leftover, 0.5f);
    }

    private static Item? StackItem(string id)
        => BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace(id));
}
