using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Primitives;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;

namespace NacreCraft.Game.World.Entity.Decoration;

//HangingEntity a decoration pinned to a wall/ceiling, maps to vanilla net.minecraft.world.entity.decoration.HangingEntity
//Carries the facing direction, support/collision survival checks, neighbour coexistence check and displaced item drop
public abstract class HangingEntity : BlockAttachedEntity
{
    protected HangingEntity(BlockPos pos, Direction direction) : base(pos)
        => SetDirectionRaw(direction);

    public Direction Direction { get; private set; } = Direction.South;

    protected void SetDirectionRaw(Direction direction) => Direction = direction;

    public Direction GetDirection() => Direction;

    protected abstract AABB CalculateBoundingBox(BlockPos pos, Direction direction);

    public abstract void PlayPlacementSound();

    public virtual void SetDirection(Direction direction)
    {
        if (direction.AxisValue == Direction.Axis.Y)
            throw new ArgumentException("Hanging entities need a horizontal direction");
        SetDirectionRaw(direction);
        YRot = direction.Get2DDataValue * 90;
        RecalculateBoundingBox();
    }

    public override AABB MakeBoundingBox(Vec3 pos) => CalculateBoundingBox(AttachedPos, Direction);

    protected override void RecalculateBoundingBox()
    {
        var box = CalculateBoundingBox(AttachedPos, Direction);
        Pos = new Vec3((box.Min.X + box.Max.X) * 0.5, (box.Min.Y + box.Max.Y) * 0.5,
            (box.Min.Z + box.Max.Z) * 0.5);
    }

    protected AABB CalculateSupportBox()
        => BoundingBox.Move(new Vec3(-Direction.StepX * 0.5, -Direction.StepY * 0.5, -Direction.StepZ * 0.5))
            .Deflate(1.0E-7);

    protected virtual AABB GetPopBox() => BoundingBox;

    protected bool CanCoexist(bool allowIntersectingSameType)
    {
        if (Level is not ServerLevel level) return true;
        var entities = level.GetEntitiesOfClass<HangingEntity>(GetPopBox(), hanging =>
        {
            if (ReferenceEquals(hanging, this)) return false;
            var intersectsSameType = !allowIntersectingSameType && ReferenceEquals(hanging.Type, Type);
            var sameDirection = hanging.Direction == Direction;
            return intersectsSameType || sameDirection;
        });
        return entities.Count == 0;
    }

    protected bool HasLevelCollision(AABB popBox)
    {
        if (Level is not ServerLevel level) return false;
        CollisionGetter collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
            (level.MaxBuildHeight - level.MinBuildHeight) >> 4);
        return !collision.NoBlockCollision(this, popBox);
    }

    internal static bool IsSolid(ServerLevel level, BlockPos pos, BlockState state)
        => BlockSupport.IsSolid(level, pos, state);

    internal static bool IsDiode(BlockState state)
        => state.Owner is BlockBehaviour { IsDiode: true };

    public override bool Survives()
    {
        if (HasLevelCollision(GetPopBox())) return false;
        if (Level is not ServerLevel level) return true;
        var supportBox = CalculateSupportBox();
        var minX = Mth.Floor(supportBox.Min.X);
        var minY = Mth.Floor(supportBox.Min.Y);
        var minZ = Mth.Floor(supportBox.Min.Z);
        var maxX = Mth.Floor(supportBox.Max.X);
        var maxY = Mth.Floor(supportBox.Max.Y);
        var maxZ = Mth.Floor(supportBox.Max.Z);
        for (var x = minX; x <= maxX; x++)
        for (var y = minY; y <= maxY; y++)
        for (var z = minZ; z <= maxZ; z++)
        {
            var pos = new BlockPos(x, y, z);
            var state = level.GetBlockState(pos);
            if (state is { } value && (IsSolid(level, pos, value) || IsDiode(value))) continue;
            return false;
        }
        return CanCoexist(false);
    }

    //SpawnAtLocation drops the item slightly off the wall, maps to vanilla spawnAtLocation
    public ItemEntity? SpawnAtLocation(ServerLevel level, ItemStack stack, float yOffset)
    {
        var entity = new ItemEntity(EntityTypes.ITEM,
            Pos.X + Direction.StepX * 0.15, Pos.Y + yOffset, Pos.Z + Direction.StepZ * 0.15, stack);
        entity.SetDefaultPickUpDelay();
        level.AddEntity(entity);
        return entity;
    }
}
