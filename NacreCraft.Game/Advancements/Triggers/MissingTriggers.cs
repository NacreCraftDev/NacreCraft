using NacreCraft.Game.Server;
using NacreCraft.Game.World;
using NacreCraft.Game.World.Damage;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using AnimalBase = NacreCraft.Game.World.Entity.Animal.Animal;

namespace NacreCraft.Game.Advancements.Triggers;

//SimpleCriterionTrigger generic base for single-instance triggers, maps to vanilla net.minecraft.advancements.triggers.SimpleCriterionTrigger
public abstract class SimpleCriterionTrigger<TInstance>(string name) : CriterionTrigger(name)
    where TInstance : CriterionTriggerInstance
{
    protected void TriggerInstance(ServerPlayer player, Func<TInstance, bool> predicate)
        => Trigger<TInstance>(player, predicate);
}

public sealed class AnyBlockInteractionTrigger(string name) : SimpleCriterionTrigger<AnyBlockInteractionTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, BlockPos pos, InteractionHand hand, ItemStack stack)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class BeeNestDestroyedTrigger(string name) : SimpleCriterionTrigger<BeeNestDestroyedTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Block block, ItemStack stack, int count)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class BredAnimalsTrigger(string name) : SimpleCriterionTrigger<BredAnimalsTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, AnimalBase parentA, AnimalBase parentB, AgeableMob? child)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class BrewedPotionTrigger(string name) : SimpleCriterionTrigger<BrewedPotionTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Holder<Potion> potion)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class ChanneledLightningTrigger(string name) : SimpleCriterionTrigger<ChanneledLightningTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, IReadOnlyList<Entity> victims)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class ConstructBeaconTrigger(string name) : SimpleCriterionTrigger<ConstructBeaconTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, int level)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class DefaultBlockInteractionTrigger(string name) : SimpleCriterionTrigger<DefaultBlockInteractionTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, BlockPos pos, ItemStack stack, InteractionHand hand)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class EffectsChangedTrigger(string name) : SimpleCriterionTrigger<EffectsChangedTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player) => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class EnchantedItemTrigger(string name) : SimpleCriterionTrigger<EnchantedItemTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack stack, int levels)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class EntityHurtPlayerTrigger(string name) : SimpleCriterionTrigger<EntityHurtPlayerTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, DamageSource source, float damage, float absorbed)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class FallAfterExplosionTrigger(string name) : SimpleCriterionTrigger<FallAfterExplosionTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Vec3 startPos, int distance)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class FilledBucketTrigger(string name) : SimpleCriterionTrigger<FilledBucketTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack stack)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class FishingRodHookedTrigger(string name) : SimpleCriterionTrigger<FishingRodHookedTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack rod, Entity? hook, ItemStack caught)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class ItemDurabilityTrigger(string name) : SimpleCriterionTrigger<ItemDurabilityTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack stack, int newDamage)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class KilledByArrowTrigger(string name) : SimpleCriterionTrigger<KilledByArrowTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, IReadOnlyList<Entity> victims, ItemStack weapon)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class LevitationTrigger(string name) : SimpleCriterionTrigger<LevitationTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, int distance, float duration)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class LightningStrikeTrigger(string name) : SimpleCriterionTrigger<LightningStrikeTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Entity lightning, IReadOnlyList<Entity> victims)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class LootTableTrigger(string name) : SimpleCriterionTrigger<LootTableTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Identifier lootTable)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class PickedUpItemTrigger(string name) : SimpleCriterionTrigger<PickedUpItemTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack pickedUp, ItemStack original)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class PlayerHurtEntityTrigger(string name) : SimpleCriterionTrigger<PlayerHurtEntityTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, LivingEntity victim, DamageSource source, float damage, float absorbed)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class PlayerInteractTrigger(string name) : SimpleCriterionTrigger<PlayerInteractTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack stack, Entity interacted)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class RecipeCraftedTrigger(string name) : SimpleCriterionTrigger<RecipeCraftedTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Identifier recipeId, IReadOnlyList<ItemStack> ingredients)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class RecipeUnlockedTrigger(string name) : SimpleCriterionTrigger<RecipeUnlockedTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Identifier recipeId)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class ShotCrossbowTrigger(string name) : SimpleCriterionTrigger<ShotCrossbowTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack stack)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class SlideDownBlockTrigger(string name) : SimpleCriterionTrigger<SlideDownBlockTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, BlockState state, BlockPos pos)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class SpearMobsTrigger(string name) : SimpleCriterionTrigger<SpearMobsTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, LivingEntity victim, float damage)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class StartRidingTrigger(string name) : SimpleCriterionTrigger<StartRidingTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Entity vehicle)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class SummonedEntityTrigger(string name) : SimpleCriterionTrigger<SummonedEntityTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Entity summoned)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class TameAnimalTrigger(string name) : SimpleCriterionTrigger<TameAnimalTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, AnimalBase animal)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class TargetBlockTrigger(string name) : SimpleCriterionTrigger<TargetBlockTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, Entity? projectile, int distance)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class UsedEnderEyeTrigger(string name) : SimpleCriterionTrigger<UsedEnderEyeTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, BlockPos pos)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}

public sealed class UsedTotemTrigger(string name) : SimpleCriterionTrigger<UsedTotemTrigger.Instance>(name)
{
    public void Trigger(ServerPlayer player, ItemStack totem)
        => TriggerInstance(player, static _ => true);
    public sealed class Instance : CriterionTriggerInstance { }
}
