using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.Server;
using GameStats = NacreCraft.Game.Stats.Stats;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Storage.Updates;
using Direction = NacreCraft.Primitives.Direction;

namespace NacreCraft.Game.World.Level.Block;

//PumpkinBlock pumpkin, maps to vanilla net.minecraft.world.level.block.PumpkinBlock
//Using shears on a pumpkin carves it into a carved pumpkin facing the clicker and drops pumpkin seeds
public class PumpkinBlock : BlockBehaviour
{
    //Sound event id for carving, maps to vanilla SoundEvents.PUMPKIN_CARVE
    private static readonly SoundEvent PumpkinCarveSound =
        new(Identifier.WithDefaultNamespace("block.pumpkin.carve"));

    private readonly string _name;

    public PumpkinBlock(string name) => _name = name;

    public override Identifier Id => Identifier.WithDefaultNamespace(_name);

    //Vanilla pumpkin hardness 1
    public override float DestroySpeed => 1f;

    //UseOn handless overload defaults to the main hand, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face)
        => UseOn(level, player, pos, state, face, InteractionHand.MainHand);

    //UseOn shears carve the pumpkin, maps to vanilla useItemOn
    public override bool UseOn(ServerLevel level, ServerPlayer player, BlockPos pos, BlockState state,
        Direction face, InteractionHand hand)
    {
        var itemStack = player.GetItemInHand(hand);
        if (itemStack.IsEmpty() || itemStack.GetItem().Id.Path != "shears") return false;
        var clickedDirection = face;
        var direction = clickedDirection.AxisValue == Direction.Axis.Y
            ? Direction.FromYRot(player.Yaw).Opposite
            : clickedDirection;
        DropCarvedSeeds(level, pos, direction);
        level.PlaySound(PumpkinCarveSound, SoundSource.Blocks, pos, 1.0f, 1.0f);
        var carvedState = Blocks.GetState("carved_pumpkin")
            .SetValue(BlockStateProperties.HorizontalFacing, direction.ToState());
        level.SetBlock(pos, carvedState,
            BlockUpdateFlags.Neighbours | BlockUpdateFlags.Clients | BlockUpdateFlags.Immediate);
        DamageShears(level, pos, player, itemStack);
        level.GameEvent(player, NacreCraft.Registry.GameEvent.Shear, pos);
        player.AwardStat(GameStats.ItemUsed.Get(itemStack.GetItem()));
        return true;
    }

    //DropCarvedSeeds spawns 1-3 pumpkin seeds pushed out of the carved face, maps to vanilla carve pumpkin loot
    private static void DropCarvedSeeds(ServerLevel level, BlockPos pos, Direction direction)
    {
        if (BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("pumpkin_seeds")) is not { } seedItem)
            return;
        var random = level.Random;
        var count = random.NextInt(3) + 1;
        var stack = new ItemStack(seedItem.BuiltInRegistryHolder, count, DataComponentPatch.Empty);
        var entity = new ItemEntity(EntityTypes.ITEM,
            pos.X + 0.5 + direction.StepX * 0.65, pos.Y + 0.1, pos.Z + 0.5 + direction.StepZ * 0.65, stack);
        entity.Velocity = new Vec3(
            0.05 * direction.StepX + random.NextDouble() * 0.02,
            0.05,
            0.05 * direction.StepZ + random.NextDouble() * 0.02);
        level.AddEntity(entity);
    }

    //DamageShears applies one durability damage to shears, breaking the stack at max damage, maps to vanilla hurtAndBreak
    private static void DamageShears(ServerLevel level, BlockPos pos, ServerPlayer player, ItemStack stack)
    {
        if (player.GameType == NacreCraft.Game.World.Level.GameType.Creative) return;
        if (stack.Get<object>(DataComponents.MAX_DAMAGE) is not int maxDamage || maxDamage <= 0) return;
        var damage = (stack.Get<object>(DataComponents.DAMAGE) as int? ?? 0) + 1;
        if (damage >= maxDamage)
        {
            stack.Shrink(1);
            level.PlaySound(SoundEvents.ItemBreak, SoundSource.Players, pos, 0.8f, 0.8f + level.Random.NextFloat() * 0.4f);
            return;
        }
        stack.Set<object>(DataComponents.DAMAGE, damage);
    }
}
