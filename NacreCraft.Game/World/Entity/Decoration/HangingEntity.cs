using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Entity.Decoration;

//HangingEntity a decoration pinned to a wall/ceiling, maps to vanilla net.minecraft.world.entity.decoration.HangingEntity
public abstract class HangingEntity : BlockAttachedEntity
{
    protected HangingEntity(BlockPos pos, Direction direction) : base(pos)
        => SetDirection(direction);

    public Direction Direction { get; private set; } = Direction.South;

    protected abstract AABB CalculateBoundingBox(BlockPos pos, Direction direction);

    public abstract void PlayPlacementSound();

    public void SetDirection(Direction direction)
    {
        if (direction.AxisValue == Direction.Axis.Y) throw new ArgumentException("Hanging entities need a horizontal direction");
        Direction = direction;
        YRot = direction.Get2DDataValue * 90;
        RecalculateBoundingBox();
    }

    protected override void RecalculateBoundingBox()
    {
        var box = CalculateBoundingBox(AttachedPos, Direction);
        Pos = new Vec3((box.Min.X + box.Max.X) * 0.5, (box.Min.Y + box.Max.Y) * 0.5,
            (box.Min.Z + box.Max.Z) * 0.5);
    }

    public override bool Survives() => true;

    //SpawnAtLocation drops the item slightly off the wall, maps to vanilla spawnAtLocation
    public ItemEntity? SpawnAtLocation(ServerLevel level, ItemStack stack, float yOffset)
    {
        var entity = new ItemEntity(EntityTypes.ITEM,
            Pos.X + Direction.StepX * 0.15, Pos.Y + yOffset, Pos.Z + Direction.StepZ * 0.15, stack);
        level.AddEntity(entity);
        return entity;
    }
}
