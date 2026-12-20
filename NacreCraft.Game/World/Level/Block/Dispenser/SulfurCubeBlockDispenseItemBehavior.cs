using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Level.Block.Dispenser;

//ISulfurCubeEquipTarget attachable sulfur cube block contract, maps to the vanilla SulfurCube.equipItem hook
//NC has not ported the sulfur cube entity yet, so any entity implementing this contract can hold a swallowed block item
public interface ISulfurCubeEquipTarget
{
    //EquipItem equips the item as the held block, returns false when the cube rejects it
    bool EquipItem(ItemStack dispensed);
}

//SulfurCubeBlockDispenseItemBehavior feeds a sulfur-cube-swallowable item to a sulfur cube in front, maps to vanilla net.minecraft.core.dispenser.SulfurCubeBlockDispenseItemBehavior
//When no cube accepts the item the base class drops it like any other dispenser behavior
public class SulfurCubeBlockDispenseItemBehavior : DefaultDispenseItemBehavior
{
    public static readonly SulfurCubeBlockDispenseItemBehavior INSTANCE = new();

    protected override ItemStack Execute(BlockSource source, ItemStack dispensed)
    {
        var target = source.Pos.Offset(FacingOf(source.State).ToPrimitive());
        return DispenseBlock(source.Level, target, dispensed) ? dispensed : base.Execute(source, dispensed);
    }

    //DispenseBlock hands one item to the first sulfur cube inside the cell, maps to vanilla dispenseBlock
    public static bool DispenseBlock(ServerLevel level, BlockPos pos, ItemStack dispensed)
    {
        var area = new AABB(pos.X, pos.Y, pos.Z, pos.X + 1.0, pos.Y + 1.0, pos.Z + 1.0);
        foreach (var entity in level.GetEntitiesOfClass<NacreCraft.Registry.Entity>(area))
        {
            if (entity is not ISulfurCubeEquipTarget target || !target.EquipItem(dispensed)) continue;
            dispensed.Shrink(1);
            return true;
        }
        return false;
    }
}
