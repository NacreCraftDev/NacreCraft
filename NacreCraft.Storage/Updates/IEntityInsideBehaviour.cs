using NacreCraft.Primitives;
using NacreCraft.Primitives.Phys;
using NacreCraft.Registry.State;

namespace NacreCraft.Storage.Updates;

//IEntityInsideBehaviour, a block's response to an entity entering, maps to vanilla BlockBehaviour.entityInside
//Dispatched from the entity's own movement, once per move, to each block its bounding box covers
public interface IEntityInsideBehaviour
{
    //OnEntityInside, an entity entered this block; it may be called more than once for the same entity in one tick if it moved more than once
    //entity is null only on the player path: the game layer injects player boxes and a player is not an entity in this codebase yet,
    //so that call has no entity to hand over
    void OnEntityInside(ServerLevel level, BlockPos pos, BlockState state, NacreCraft.Registry.Entity? entity);
}

//IStepOnBehaviour block step-on response, maps to vanilla BlockBehaviour.stepOn
//Dispatched while an entity stands on the block, used by slime, magma and redstone ore
public interface IStepOnBehaviour
{
    void StepOn(ServerLevel level, BlockPos pos, BlockState state, NacreCraft.Registry.Entity entity);
}

//IFallOnBehaviour block landing response, maps to vanilla BlockBehaviour.fallOn
//Dispatched when an entity lands after falling, used by slime, hay, powder snow and dripstone
public interface IFallOnBehaviour
{
    void FallOn(ServerLevel level, BlockState state, BlockPos pos, NacreCraft.Registry.Entity entity,
        double fallDistance);
}

//IEntityInsideCollisionShapeProvider block shape used to test whether an entity is inside the block, maps to vanilla getEntityInsideCollisionShape
//Blocks whose collision shape is empty but still need entityInside (portals, web, bubble column) either override the shape or fall back to the full cell
public interface IEntityInsideCollisionShapeProvider
{
    VoxelShape GetEntityInsideCollisionShape(BlockState state, BlockGetter? level, BlockPos pos,
        NacreCraft.Registry.Entity entity);
}
