using NacreCraft.Game.Server;
using NacreCraft.Game.World.Inventory;
using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util.Random;
using StructureJigsaw = NacreCraft.Game.World.Level.LevelGen.Structure.JigsawBlock;
using StructureMirror = NacreCraft.Game.World.Level.LevelGen.Structure.Mirror;
using StructureRotation = NacreCraft.Game.World.Level.LevelGen.Structure.Rotation;
using StructureTransforms = NacreCraft.Game.World.Level.LevelGen.Structure.StructureTransforms;
using FrontAndTop = NacreCraft.Registry.Enums.FrontAndTop;
using GameStats = NacreCraft.Game.Stats.Stats;

namespace NacreCraft.Game.World.Level.Block;

//CrafterBlock crafter, maps to vanilla net.minecraft.world.level.block.CrafterBlock
//A six-tick crafting machine triggered by redstone; its facing and top orientation select where crafted items are dispensed
public class CrafterBlock : BaseEntityBlock
{
    //CraftingProperty whether the crafting animation is running, maps to vanilla CRAFTING
    public static readonly BooleanProperty CraftingProperty = new("crafting");

    //OrientationProperty front and top orientation, maps to vanilla ORIENTATION
    public static readonly EnumProperty<FrontAndTop> OrientationProperty = new("orientation");

    //TriggeredProperty whether a redstone signal triggered the craft, maps to vanilla TRIGGERED
    public static readonly BooleanProperty TriggeredProperty = BlockStateProperties.Triggered;

    //Trigger delay before dispensing, maps to vanilla CRAFTING_TICK_DELAY
    private const int CraftingTickDelay = 4;

    private readonly string _name;

    public CrafterBlock(string name) : base(name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //ExplosionResistance crafter blast resistance 3.5, maps to vanilla strength(1.5f, 3.5f)
    public override float ExplosionResistance => 3.5f;

    //Properties states follow crafting|orientation|triggered in blocks.txt
    public override IDictionary<string, PropertyBase> Properties => new Dictionary<string, PropertyBase>
    {
        ["crafting"] = CraftingProperty,
        ["orientation"] = OrientationProperty,
        ["triggered"] = TriggeredProperty,
    };

    //Default state is not crafting, faces north with top up and is not triggered, maps to vanilla constructor
    protected override BlockState CreateDefaultState()
        => base.CreateDefaultState()
            .SetValue(CraftingProperty, false)
            .SetValue(OrientationProperty, FrontAndTop.north_up)
            .SetValue(TriggeredProperty, false);

    //DestroySpeed crafter hardness 1.5, maps to vanilla strength(1.5f, 3.5f)
    public override float DestroySpeed => 1.5f;

    public override bool HasAnalogOutputSignal => true;

    //GetAnalogOutputSignal comparator reads the crafter's stored signal, maps to vanilla getAnalogOutputSignal
    public override int GetAnalogOutputSignal(ServerLevel level, BlockPos pos, BlockState state, Direction direction)
        => level.GetBlockEntity<CrafterBlockEntity>(pos)?.GetRedstoneSignal() ?? 0;

    //NeighborChanged schedules a craft on the rising edge and clears triggered/crafting on the falling edge, maps to vanilla neighborChanged
    public override void NeighborChanged(ServerLevel level, BlockPos pos, BlockState state,
        NacreCraft.Registry.Block changedBlock, bool movedByPiston)
    {
        var shouldTrigger = level.HasNeighborSignal(pos);
        var isTriggered = state.GetValue(TriggeredProperty);
        if (shouldTrigger && !isTriggered)
        {
            level.ScheduleTick(pos, this, CraftingTickDelay);
            level.SetBlock(pos, state.SetValue(TriggeredProperty, true), 2);
            level.GetBlockEntity<CrafterBlockEntity>(pos)?.SetTriggered(true);
        }
        else if (!shouldTrigger && isTriggered)
        {
            level.SetBlock(pos,
                state.SetValue(TriggeredProperty, false).SetValue(CraftingProperty, false), 2);
            level.GetBlockEntity<CrafterBlockEntity>(pos)?.SetTriggered(false);
        }
    }

    //Tick dispenses the crafted result when the scheduled tick fires, maps to vanilla tick
    public override void Tick(ServerLevel level, BlockPos pos, BlockState state, RandomSource random)
        => DispenseFrom(state, level, pos);

    //NewBlockEntity creates the crafter block entity holding the 3x3 grid and slot states, maps to vanilla newBlockEntity
    public override BlockEntity? NewBlockEntity(BlockPos pos, BlockState state) => new CrafterBlockEntity(pos);

    //GetStateForPlacement computes orientation from the player's looking and horizontal directions, maps to vanilla getStateForPlacement
    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing)
        => GetStateForPlacement(level, pos, face, horizontalFacing, horizontalFacing);

    public override BlockState? GetStateForPlacement(ServerLevel level, BlockPos pos, Direction face,
        Direction horizontalFacing, Direction lookingDirection)
    {
        var nearestLookingDirection = lookingDirection.Opposite;
        var verticalDirection = nearestLookingDirection == Direction.Down
            ? horizontalFacing.Opposite
            : nearestLookingDirection == Direction.Up
                ? horizontalFacing
                : Direction.Up;
        var orientation = StructureJigsaw.FromFrontAndTop(nearestLookingDirection, verticalDirection);
        return DefaultBlockState
            .SetValue(OrientationProperty, orientation)
            .SetValue(CraftingProperty, false)
            .SetValue(TriggeredProperty, level.HasNeighborSignal(pos));
    }

    //SetPlacedBy schedules the first craft when placed already triggered, maps to vanilla setPlacedBy
    public override void SetPlacedBy(ServerLevel level, BlockPos pos, BlockState state, ServerPlayer player)
    {
        if (state.GetValue(TriggeredProperty)) level.ScheduleTick(pos, this, CraftingTickDelay);
    }

    //AffectNeighborsAfterRemoval notifies neighbours so comparators recompute, maps to vanilla affectNeighborsAfterRemoval
    public override void AffectNeighborsAfterRemoval(ServerLevel level, BlockPos pos, BlockState state,
        bool movedByPiston)
        => Containers.UpdateNeighboursAfterDestroy(state, level, pos);

    //UseOn right-click opens the crafter screen, maps to vanilla useWithoutItem
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state, Direction face)
    {
        if (level.GetBlockEntity<BlockEntity>(pos) is MenuProvider provider) player.OpenMenu(provider);
        return true;
    }

    //DispenseFrom crafts the current 3x3 grid and dispenses the result, maps to vanilla dispenseFrom
    protected virtual void DispenseFrom(BlockState state, ServerLevel level, BlockPos pos)
    {
        if (level.GetBlockEntity<CrafterBlockEntity>(pos) is not { } crafter) return;
        var input = ((CraftingContainer)crafter).AsCraftInput();
        var recipe = RecipeManager.Active?.FindCraftingRecipe(input);
        if (recipe?.Value is not CraftingRecipe crafting)
        {
            level.LevelEvent(1050, pos, 0);
            return;
        }
        var result = crafting.Assemble(input);
        if (result.IsEmpty())
        {
            level.LevelEvent(1050, pos, 0);
            return;
        }
        crafter.SetCraftingTicksRemaining(6);
        level.SetBlock(pos, state.SetValue(CraftingProperty, true), 2);
        var front = StructureJigsaw.FrontOf(state.GetValue(OrientationProperty));
        DispenseItem(level, pos, result, front);
        for (var i = 0; i < CrafterBlockEntity.ContainerSize; i++)
            if (!crafter.GetItem(i).IsEmpty())
                crafter.RemoveItem(i, 1);
        crafter.SetChanged();
        level.LevelEvent(1049, pos, 0);
        level.LevelEvent(2010, pos, front.Id3D);
    }

    //DispenseItem inserts the crafted stack into the container in front, dropping any remainder as an item entity
    private static void DispenseItem(ServerLevel level, BlockPos pos, ItemStack result, Direction direction)
    {
        var remaining = result.Copy();
        var targetPos = pos.Offset(direction);
        if (level.GetBlockEntity<BlockEntity>(targetPos) is Container target)
        {
            for (var i = 0; i < target.Size && !remaining.IsEmpty(); i++)
            {
                var existing = target.GetItem(i);
                if (!existing.IsEmpty() && existing.IsSameItemAndComponentsAs(remaining)
                    && existing.GetCount() < existing.GetMaxStackSize())
                {
                    var add = Math.Min(existing.GetMaxStackSize() - existing.GetCount(), remaining.GetCount());
                    target.SetItem(i, existing.CopyWithCount(existing.GetCount() + add));
                    remaining.Shrink(add);
                }
            }
            for (var i = 0; i < target.Size && !remaining.IsEmpty(); i++)
            {
                if (!target.GetItem(i).IsEmpty() || !target.CanPlaceItem(i, remaining)) continue;
                var add = Math.Min(remaining.GetMaxStackSize(), remaining.GetCount());
                target.SetItem(i, remaining.CopyWithCount(add));
                remaining.Shrink(add);
            }
        }
        if (remaining.IsEmpty()) return;
        var center = new Vec3(pos.X + 0.5 + direction.StepX * 0.7, pos.Y + 0.5, pos.Z + 0.5 + direction.StepZ * 0.7);
        var drop = new ItemEntity(EntityTypes.ITEM, center.X, center.Y, center.Z, remaining);
        drop.SetPickUpDelay(6);
        drop.Velocity = new Vec3(direction.StepX * 0.2, 0.1, direction.StepZ * 0.2);
        level.AddEntity(drop);
    }

    //Rotate turns the orientation with the structure rotation, maps to vanilla rotate
    public virtual BlockState Rotate(BlockState state, StructureRotation rotation)
    {
        var orientation = state.GetValue(OrientationProperty);
        var rotated = StructureJigsaw.FromFrontAndTop(
            StructureTransforms.Rotate(rotation, StructureJigsaw.FrontOf(orientation)),
            StructureTransforms.Rotate(rotation, StructureJigsaw.TopOf(orientation)));
        return state.SetValue(OrientationProperty, rotated);
    }

    //Mirror mirrors the orientation, maps to vanilla mirror
    public virtual BlockState Mirror(BlockState state, StructureMirror mirror)
    {
        var orientation = state.GetValue(OrientationProperty);
        var mirrored = StructureJigsaw.FromFrontAndTop(
            StructureTransforms.MirrorDirection(mirror, StructureJigsaw.FrontOf(orientation)),
            StructureTransforms.MirrorDirection(mirror, StructureJigsaw.TopOf(orientation)));
        return state.SetValue(OrientationProperty, mirrored);
    }
}
