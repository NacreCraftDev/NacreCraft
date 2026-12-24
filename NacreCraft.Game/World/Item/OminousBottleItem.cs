using NacreCraft.Game.Network.Protocol.Game;
using NacreCraft.Game.World.Effect;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Level;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.World.Items;

//OminousBottleItem drinkable bottle that grants bad omen, maps to vanilla net.minecraft.world.item.Items.OMINOUS_BOTTLE
//The item's consumable component and amplifier component are simplified to the fixed drink use path below
public sealed class OminousBottleItem(string name) : Item, IItemBehaviour
{
    public override Identifier Id => Identifier.WithDefaultNamespace(name);

    public override int GetDefaultMaxStackSize() => 1;

    public InteractionResult Use(ServerLevel level, Player player, InteractionHand hand, ItemStack stack)
        => InteractionResult.Consume;

    public int GetUseDuration(ItemStack stack, LivingEntity user) => 32;

    public ItemUseAnimation GetUseAnimation(ItemStack stack) => ItemUseAnimation.Drink;

    public ItemStack FinishUsing(ServerLevel level, Player player, ItemStack stack)
    {
        var amplifier = stack.Get<object>(DataComponents.OMINOUS_BOTTLE_AMPLIFIER) as OminousBottleAmplifier
                        ?? new OminousBottleAmplifier(0);
        player.AddEffect(new MobEffectInstance(MobEffects.BAD_OMEN, OminousBottleAmplifier.EffectDuration,
            amplifier.Value, false, true));
        player.PlaySound(SoundEvents.OminousBottleDispose, 1f, 1f);
        if (!player.HasInfiniteMaterials()) stack.Shrink(1);
        return stack.IsEmpty() ? ItemStack.Empty : stack;
    }
}
