using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry.Enums;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
//Direction exists in both Primitives and Registry.Enums; geometry and state each use what they need here
using Direction = NacreCraft.Primitives.Direction;
//The namespace segment Items clashes with the registry class, so item instances must go through the alias
using NCItems = NacreCraft.Game.World.Items.Items;

namespace NacreCraft.Game.World.Level.Block.Dispenser;

//DispenseItemBehavior dispense behavior for one item, maps to vanilla net.minecraft.core.dispenser.DispenseItemBehavior
//The return value is written back to the dispenser slot; consumed items must be subtracted from the stack yourself
public interface DispenseItemBehavior
{
    //Dispense handles one dispense
    ItemStack Dispense(BlockSource source, ItemStack dispensed);
}

//DefaultDispenseItemBehavior default dispense behavior, drops one item in front of the dispenser, maps to the vanilla class of the same name
public class DefaultDispenseItemBehavior : DispenseItemBehavior
{
    //DefaultAccuracy scatter of the drop, maps to vanilla 6
    private const int DefaultAccuracy = 6;

    //Dispense runs the behavior and adds sound and animation, maps to vanilla dispense
    public ItemStack Dispense(BlockSource source, ItemStack dispensed)
    {
        var result = Execute(source, dispensed);
        PlaySound(source);
        PlayAnimation(source);
        return result;
    }

    //Execute default implementation drops one item, maps to vanilla execute
    protected virtual ItemStack Execute(BlockSource source, ItemStack dispensed)
    {
        var direction = FacingOf(source.State).ToPrimitive();
        var position = Blocks.DispenserBlock.GetDispensePosition(source);
        SpawnItem(source.Level, SplitOne(dispensed), DefaultAccuracy, direction, position);
        return dispensed;
    }

    //PlaySound plays the dispense sound, maps to world event 1000 of vanilla playDefaultSound
    protected virtual void PlaySound(BlockSource source) => PlayDefaultSound(source);

    //PlayAnimation plays the dispense animation, maps to world event 2000 of vanilla playDefaultAnimation
    protected virtual void PlayAnimation(BlockSource source) => PlayDefaultAnimation(source);

    //PlayDefaultSound posts the plain dispenser sound event, maps to vanilla playDefaultSound
    private static void PlayDefaultSound(BlockSource source)
        => source.Level.LevelEvent(1000, source.Pos, 0);

    //PlayDefaultAnimation posts the dispenser mouth animation, maps to vanilla playDefaultAnimation
    private static void PlayDefaultAnimation(BlockSource source)
        => source.Level.LevelEvent(2000, source.Pos, FacingOf(source.State).ToPrimitive().Id3D);

    //SpawnItem drops the item entity at the landing point, initial velocity along the facing with triangular spread, maps to vanilla spawnItem
    public static void SpawnItem(ServerLevel level, ItemStack stack, int accuracy, Direction direction, Vec3 position)
    {
        if (stack.IsEmpty()) return;
        //For vertical facings the spawn point drops less to avoid landing at its own feet, maps to the 0.125 versus 0.15625 branch in vanilla
        var spawnY = direction.AxisValue == Direction.Axis.Y ? position.Y - 0.125 : position.Y - 0.15625;
        var drop = new ItemEntity(EntityTypes.ITEM, position.X, spawnY, position.Z, stack);
        var pow = Random.Shared.NextDouble() * 0.1 + 0.2;
        var deviation = 0.0172275 * accuracy;
        drop.Velocity = new Vec3(
            Triangle(direction.StepX * pow, deviation),
            Triangle(0.2, deviation),
            Triangle(direction.StepZ * pow, deviation));
        drop.SetDefaultPickUpDelay();
        level.AddEntity(drop);
    }

    //SplitOne takes one from the stack and decrements it, maps to vanilla ItemStack.split(1)
    protected static ItemStack SplitOne(ItemStack stack)
    {
        if (stack.IsEmpty()) return ItemStack.Empty;
        var one = stack.CopyWithCount(1);
        stack.Shrink(1);
        return one;
    }

    //ConsumeOne charges one item for a reusable tool that vanilla would damage instead
    //nc has no durability system, so flint and steel and shears are consumed one per successful use, matching the hand-use path
    protected static void ConsumeOne(ItemStack stack) => stack.Shrink(1);

    //ConsumeWithRemainder consumes one item and returns the remainder when the slot empties, maps to vanilla consumeWithRemainder
    //A stack with items left keeps its slot; the remainder is inserted into the dispenser or dropped in front when it is full
    protected static ItemStack ConsumeWithRemainder(BlockSource source, ItemStack dispensed, ItemStack remainder)
    {
        dispensed.Shrink(1);
        if (dispensed.IsEmpty()) return remainder;
        AddToInventoryOrDispense(source, remainder);
        return dispensed;
    }

    //AddToInventoryOrDispense puts the remainder back into the dispenser, dropping it in front with the default dispense sound when full
    //Maps to vanilla addToInventoryOrDispense
    private static void AddToInventoryOrDispense(BlockSource source, ItemStack remainder)
    {
        if (remainder.IsEmpty()) return;
        var leftover = source.BlockEntity.InsertItem(remainder);
        if (leftover.IsEmpty()) return;
        var direction = FacingOf(source.State).ToPrimitive();
        SpawnItem(source.Level, leftover, DefaultAccuracy, direction, Blocks.DispenserBlock.GetDispensePosition(source));
        PlayDefaultSound(source);
        PlayDefaultAnimation(source);
    }

    //FacingOf reads the facing from the block state; block states use Registry.Enums.Direction
    protected static NacreCraft.Registry.Enums.Direction FacingOf(BlockState state)
        => state.GetValue(BlockStateProperties.FacingProperty);

    //Triangle triangular distribution random, maps to vanilla RandomSource.triangle
    private static double Triangle(double mean, double deviation)
        => mean + deviation * (Random.Shared.NextDouble() - Random.Shared.NextDouble());
}

//ProjectileDispenseBehavior shoots projectile items, maps to vanilla ProjectileDispenseBehavior
//Landing point, initial velocity and spread all come from the item's own DispenseConfig
public sealed class ProjectileDispenseBehavior : DefaultDispenseItemBehavior
{
    private readonly ProjectileItem _item;
    private readonly DispenseConfig _config;

    public ProjectileDispenseBehavior(ProjectileItem item)
    {
        _item = item;
        _config = item.CreateDispenseConfig();
    }

    protected override ItemStack Execute(BlockSource source, ItemStack dispensed)
    {
        var direction = FacingOf(source.State).ToPrimitive();
        var position = _config.PositionFunction(source, direction);
        var projectile = _item.AsProjectile(position, dispensed);
        _item.Shoot(projectile, direction.StepX, direction.StepY, direction.StepZ, _config.Power, _config.Uncertainty);
        source.Level.AddEntity(projectile);
        dispensed.Shrink(1);
        return dispensed;
    }

    //PlaySound projectile dispenses use the dispenser shoot sound; an event id in the config takes priority, maps to vanilla playSound
    protected override void PlaySound(BlockSource source)
        => source.Level.LevelEvent(_config.OverrideDispenseEvent ?? 1002, source.Pos, 0);
}

//DispenseBehaviors built-in dispense behavior registration, maps to vanilla DispenseItemBehavior.bootStrap
//Items whose behavior needs an unported subsystem are not registered yet; boats, minecarts, spawn eggs and the like wait until the matching entity, item and component systems land
public static class DispenseBehaviors
{
    //Bootstrap attaches dispense behaviors to projectile items, flint and steel and buckets; must be called after the item registry is filled
    public static void Bootstrap()
    {
        Blocks.DispenserBlock.RegisterProjectileBehavior((ProjectileItem)NCItems.ARROW);
        Blocks.DispenserBlock.RegisterProjectileBehavior((ProjectileItem)NCItems.SNOWBALL);
        Blocks.DispenserBlock.RegisterProjectileBehavior((ProjectileItem)NCItems.EGG);
        Blocks.DispenserBlock.RegisterProjectileBehavior((ProjectileItem)NCItems.ENDER_PEARL);
        Blocks.DispenserBlock.RegisterProjectileBehavior((ProjectileItem)NCItems.FIRE_CHARGE);
        Blocks.DispenserBlock.RegisterProjectileBehavior((ProjectileItem)NCItems.WIND_CHARGE);
        Blocks.DispenserBlock.RegisterBehavior(NCItems.FLINT_AND_STEEL, new FlintAndSteelDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.WATER_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.LAVA_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.POWDER_SNOW_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.PUFFERFISH_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.SALMON_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.COD_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.TROPICAL_FISH_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.AXOLOTL_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.SULFUR_CUBE_BUCKET, new BucketDispenseItemBehavior());
        Blocks.DispenserBlock.RegisterBehavior(NCItems.TADPOLE_BUCKET, new BucketDispenseItemBehavior());
    }
}
