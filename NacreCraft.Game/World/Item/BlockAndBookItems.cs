using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Crafting;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Context;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//DoubleHighBlockItem a block item occupying two vertical cells, maps to vanilla net.minecraft.world.item.DoubleHighBlockItem
//Doors and double plants write their other half from the block's own placement hook; the item clears the cell above before placing
public sealed class DoubleHighBlockItem(string name, NacreCraft.Registry.Block placedBlock) : BlockItem(name, placedBlock)
{
    public override bool PlaceBlock(PersistentServerLevel level,
        PlayerList players, BlockPos pos, BlockState state, BlockPlaceContext context)
    {
        var above = pos.Offset(Direction.Up);
        var aboveState = level.GetFluidState(above).IsWater
            ? Blocks.WATER.DefaultBlockState
            : Blocks.AIR.DefaultBlockState;
        level.SetBlock(above, aboveState, 27);
        return base.PlaceBlock(level, players, pos, state, context);
    }
}

//StandingAndWallBlockItem a block item with a wall variant, maps to vanilla net.minecraft.world.item.StandingAndWallBlockItem
//Tries the nearest looking directions and picks standing or wall variant based on the attachment direction
public class StandingAndWallBlockItem : BlockItem
{
    private readonly Direction _attachmentDirection;

    public StandingAndWallBlockItem(string name, NacreCraft.Registry.Block standingBlock,
        NacreCraft.Registry.Block wallBlock, Direction? attachmentDirection = null)
        : base(name, standingBlock, wallBlock)
        => _attachmentDirection = attachmentDirection ?? Direction.Down;

    public NacreCraft.Registry.Block WallVariant => WallBlock!;

    protected virtual bool CanPlace(ServerLevel level, BlockState possibleState, BlockPos pos)
        => possibleState.Owner is not BlockBehaviour behaviour || behaviour.CanSurvive(level, pos, possibleState);

    public override BlockState? GetPlacementState(BlockPlaceContext context)
    {
        var level = context.GetLevel();
        var pos = context.GetClickedPos();
        var face = context.GetClickedFace();
        var horizontal = context.GetHorizontalDirection();
        var looking = context.GetNearestLookingDirection();
        var click = context.GetClickLocation();
        var local = new Vec3(click.X - pos.X, click.Y - pos.Y, click.Z - pos.Z);
        BlockState? wallState = WallBlock is BlockBehaviour wallBehaviour
            ? wallBehaviour.GetStateForPlacement(level, pos, face, horizontal, looking, local)
            : WallBlock?.DefaultBlockState;
        BlockState? standingState = PlacedBlock is BlockBehaviour standingBehaviour
            ? standingBehaviour.GetStateForPlacement(level, pos, face, horizontal, looking, local)
            : PlacedBlock.DefaultBlockState;
        foreach (var direction in context.GetNearestLookingDirections())
        {
            if (direction == _attachmentDirection.Opposite) continue;
            var possibleState = direction == _attachmentDirection ? standingState : wallState;
            if (possibleState is { } state && CanPlace(level, state, pos)) return state;
        }
        return null;
    }
}

//SignItem a sign block item, maps to vanilla net.minecraft.world.item.SignItem
public class SignItem : StandingAndWallBlockItem
{
    public SignItem(string name, NacreCraft.Registry.Block signBlock, NacreCraft.Registry.Block wallBlock)
        : this(name, signBlock, wallBlock, Direction.Down)
    {
    }

    public SignItem(string name, NacreCraft.Registry.Block signBlock, NacreCraft.Registry.Block wallBlock,
        Direction attachmentDirection) : base(name, signBlock, wallBlock, attachmentDirection)
    {
    }

    public override int GetDefaultMaxStackSize() => 16;

    public override bool UpdateCustomBlockEntityTag(PersistentServerLevel level,
        BlockPos pos, ServerPlayer player, ItemStack itemStack, BlockState placedState)
    {
        var success = base.UpdateCustomBlockEntityTag(level, pos, player, itemStack, placedState);
        if (!success && player is not null && placedState.Owner is SignBlock signBlock
            && level.GetBlockEntity<SignBlock.SignEntity>(pos) is { } sign)
            signBlock.OpenTextEdit(player, sign, true);
        return success;
    }
}

//HangingSignItem a hanging sign block item, maps to vanilla net.minecraft.world.item.HangingSignItem
public sealed class HangingSignItem(string name, NacreCraft.Registry.Block ceilingBlock,
    NacreCraft.Registry.Block wallBlock) : SignItem(name, ceilingBlock, wallBlock, Direction.Up)
{
    protected override bool CanPlace(ServerLevel level, BlockState possibleState, BlockPos pos)
    {
        if (possibleState.Owner is WallHangingSignBlock wallHangingSign
            && !wallHangingSign.CanPlace(possibleState, level, pos))
            return false;
        return base.CanPlace(level, possibleState, pos);
    }
}

//ScaffoldingBlockItem a scaffolding block item, maps to vanilla net.minecraft.world.item.ScaffoldingBlockItem
//Climbs an existing scaffolding column when placed against it and does not require a supporting block
public sealed class ScaffoldingBlockItem(string name, NacreCraft.Registry.Block placedBlock) : BlockItem(name, placedBlock)
{
    public override bool MustSurvive => false;

    public override BlockPlaceContext? UpdatePlacementContext(BlockPlaceContext context)
    {
        var level = context.GetLevel();
        var pos = context.GetClickedPos();
        var replacedState = level.GetBlockState(pos);
        if (replacedState is { Owner: Blocks.ScaffoldingBlock })
        {
            var direction = context.IsSecondaryUseActive()
                ? context.GetClickedFace().Opposite
                : context.GetClickedFace() == Direction.Up ? context.GetHorizontalDirection() : Direction.Up;
            var placementPos = pos.Offset(direction);
            var horizontalDistance = 0;
            while (horizontalDistance < 7)
            {
                var state = level.GetBlockState(placementPos);
                if (state is not { Owner: Blocks.ScaffoldingBlock })
                {
                    if (state is { Owner: BlockBehaviour behaviour } && behaviour.CanBeReplaced)
                        return BlockPlaceContext.At(context, placementPos, direction);
                    return null;
                }
                placementPos = placementPos.Offset(direction);
                if (direction.AxisValue != Direction.Axis.Y) horizontalDistance++;
            }
            return null;
        }
        return context;
    }
}

//PlaceOnWaterBlockItem a block item placed directly on water, maps to vanilla net.minecraft.world.item.PlaceOnWaterBlockItem
public sealed class PlaceOnWaterBlockItem(string name, NacreCraft.Registry.Block placedBlock) : BlockItem(name, placedBlock);

//WritableBookItem a book and quill, maps to vanilla net.minecraft.world.item.WritableBookItem
//The client opens the edit screen from its local copy; the server awards the use statistic
public sealed class WritableBookItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 1;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (player is ServerPlayer serverPlayer)
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
        return InteractionResult.Success;
    }
}

//WrittenBookItem a written book, maps to vanilla net.minecraft.world.item.WrittenBookItem
//Resolves content and sends the open-book packet to the reader
public sealed class WrittenBookItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 16;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        if (player is ServerPlayer serverPlayer)
        {
            serverPlayer.OpenItemGui(stack, hand);
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
        }
        return InteractionResult.Success;
    }
}

//KnowledgeBookItem a knowledge book, maps to vanilla net.minecraft.world.item.KnowledgeBookItem
//Use consumes the book and unlocks every recipe listed in the RECIPES component
public sealed class KnowledgeBookItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);
    public override int GetDefaultMaxStackSize() => 1;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
    {
        var recipes = stack.Get<object>(DataComponents.RECIPES) as IReadOnlyList<Identifier>
                      ?? Array.Empty<Identifier>();
        if (!player.HasInfiniteMaterials()) stack.Shrink(1);
        if (recipes.Count == 0) return InteractionResult.Fail;
        var manager = RecipeManager.Active;
        if (manager is null) return InteractionResult.Fail;
        var found = new List<RecipeHolder>(recipes.Count);
        foreach (var id in recipes)
        {
            var holder = manager.GetRecipe(id);
            if (holder is null) return InteractionResult.Fail;
            found.Add(holder);
        }
        if (player is ServerPlayer serverPlayer)
        {
            serverPlayer.AwardRecipes(found);
            serverPlayer.AwardStat(NacreCraft.Game.Stats.Stats.ItemUsed.Get(this));
        }
        return InteractionResult.SuccessServer;
    }
}
