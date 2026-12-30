using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.World.Items.Enchanting;

//EnchantmentHelper enchantment queries on item stacks, maps to vanilla net.minecraft.world.item.enchantment.EnchantmentHelper
//Only the component level helpers are ported; effect processing needs the effect component table and the entity/loot layers
public static class EnchantmentHelper
{
    //GetComponentType enchantments live in STORED_ENCHANTMENTS on an enchanted book, ENCHANTMENTS elsewhere; an empty stack has no item to check
    private static DataComponentType<object> GetComponentType(ItemStack stack)
        => !stack.IsEmpty() && stack.GetItem().Id.Path == "enchanted_book"
            ? DataComponents.STORED_ENCHANTMENTS
            : DataComponents.ENCHANTMENTS;

    //GetEnchantments reads the relevant enchantment component, empty when absent
    public static ItemEnchantments GetEnchantments(ItemStack stack, DataComponentType<object> componentType)
        => stack.Get(componentType) as ItemEnchantments ?? ItemEnchantments.Empty;

    //GetItemEnchantmentLevel level of one enchantment on the stack, 0 when absent, maps to vanilla getItemEnchantmentLevel
    public static int GetItemEnchantmentLevel(Holder<NacreCraft.Registry.Enchantment> enchantment, ItemStack stack)
        => GetEnchantments(stack, GetComponentType(stack)).GetLevel(enchantment);

    //GetEnchantmentLevel highest level of one enchantment across the living entity's matching equipment slots, maps to vanilla getEnchantmentLevel
    public static int GetEnchantmentLevel(Holder<NacreCraft.Registry.Enchantment> enchantment, LivingEntity entity)
    {
        if (enchantment.Value is not Enchantment data) return 0;
        var best = 0;
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            var allowed = false;
            foreach (var group in data.Definition.Slots)
                if (group.Test(slot))
                {
                    allowed = true;
                    break;
                }
            if (!allowed) continue;
            var stack = entity.GetItemBySlot(slot);
            if (stack.IsEmpty()) continue;
            var level = GetItemEnchantmentLevel(enchantment, stack);
            if (level > best) best = level;
        }
        return best;
    }

    //GetEnchantmentsForCrafting the stack's crafting enchantments, maps to vanilla getEnchantmentsForCrafting
    public static ItemEnchantments GetEnchantmentsForCrafting(ItemStack stack)
        => GetEnchantments(stack, GetComponentType(stack));

    //CanStoreEnchantments whether the stack has an enchantment component at all, maps to vanilla canStoreEnchantments
    public static bool CanStoreEnchantments(ItemStack stack) => stack.Get(GetComponentType(stack)) is ItemEnchantments;

    //SetEnchantments overwrites the stack's enchantments, maps to vanilla setEnchantments
    public static void SetEnchantments(ItemStack stack, ItemEnchantments enchantments)
        => stack.Set(GetComponentType(stack), enchantments);

    //UpdateEnchantments mutates a copy of the stack's enchantments and writes it back, maps to vanilla updateEnchantments
    public static ItemEnchantments UpdateEnchantments(ItemStack stack, Action<ItemEnchantments.Mutable> updater)
    {
        var componentType = GetComponentType(stack);
        var current = stack.Get(componentType) as ItemEnchantments;
        if (current is null) return ItemEnchantments.Empty;
        var mutable = new ItemEnchantments.Mutable(current);
        updater(mutable);
        var updated = mutable.ToImmutable();
        stack.Set(componentType, updated);
        return updated;
    }

    //GetTridentSpinAttackStrength sums the spin attack strength enchantment effects, maps to vanilla getTridentSpinAttackStrength
    public static float GetTridentSpinAttackStrength(ItemStack stack, LivingEntity holder)
    {
        var strength = 0.0f;
        foreach (var (enchantmentHolder, level) in GetEnchantmentsForCrafting(stack).EntrySet)
        {
            if (enchantmentHolder.Value is not Enchantment enchantment) continue;
            if (enchantment.Effects.Get<object>(EnchantmentEffectComponents.TRIDENT_SPIN_ATTACK_STRENGTH)
                is NacreCraft.Registry.EnchantmentValueEffect effect)
                strength = effect.Process(level, holder.GetRandom(), strength);
        }
        return strength;
    }

    //Has whether any enchantment on the stack carries the given effect component, maps to vanilla EnchantmentHelper.has
    public static bool Has(ItemStack stack, DataComponentType<object> effectType)
    {
        foreach (var holder in GetEnchantmentsForCrafting(stack).EntrySet.Keys)
            if (holder.Value is Enchantment enchantment && enchantment.Effects.Get<object>(effectType) is not null)
                return true;
        return false;
    }

    //HasTag whether any enchantment on the stack belongs to the tag, maps to vanilla EnchantmentHelper.hasTag
    public static bool HasTag(ItemStack stack, TagKey<NacreCraft.Registry.Enchantment> tag)
    {
        foreach (var holder in GetEnchantmentsForCrafting(stack).EntrySet.Keys)
            if (holder.Is(tag)) return true;
        return false;
    }

    //HasAnyEnchantments whether either enchantment component is non-empty, maps to vanilla hasAnyEnchantments
    public static bool HasAnyEnchantments(ItemStack stack)
        => GetEnchantments(stack, DataComponents.ENCHANTMENTS) is { IsEmpty: false }
           || GetEnchantments(stack, DataComponents.STORED_ENCHANTMENTS) is { IsEmpty: false };

    //GetEnchantmentCost the level cost of one enchanting table slot, maps to vanilla getEnchantmentCost
    public static int GetEnchantmentCost(RandomSource random, int slot, int bookcases, ItemStack itemStack)
    {
        if (itemStack.Get<object>(DataComponents.ENCHANTABLE) is not Enchantable) return 0;
        if (bookcases > 15) bookcases = 15;
        var selected = random.NextInt(8) + 1 + (bookcases >> 1) + random.NextInt(bookcases + 1);
        if (slot == 0) return Math.Max(selected / 3, 1);
        if (slot == 1) return selected * 2 / 3 + 1;
        return Math.Max(selected, bookcases * 2);
    }

    //Enchant upgrades the enchantment on the stack, maps to vanilla ItemStack.enchant
    public static void Enchant(ItemStack stack, Holder<NacreCraft.Registry.Enchantment> enchantment, int level)
    {
        if (stack.IsEmpty()) return;
        var componentType = GetComponentType(stack);
        var current = stack.Get(componentType) as ItemEnchantments ?? ItemEnchantments.Empty;
        var mutable = new ItemEnchantments.Mutable(current);
        mutable.Upgrade(enchantment, level);
        stack.Set(componentType, mutable.ToImmutable());
    }

    //CreateBook builds an enchanted book carrying one enchantment, maps to vanilla createBook
    public static ItemStack CreateBook(EnchantmentInstance enchantment)
    {
        var bookItem = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("enchanted_book"));
        if (bookItem is null) return ItemStack.Empty;
        var stack = new ItemStack(bookItem.BuiltInRegistryHolder, 1, DataComponentPatch.Empty);
        Enchant(stack, enchantment.Enchantment, enchantment.Level);
        return stack;
    }

    //EnchantItem applies random enchantments to a stack, maps to vanilla enchantItem
    public static ItemStack EnchantItem(RandomSource random, ItemStack itemStack, int enchantmentCost,
        IEnumerable<Holder<NacreCraft.Registry.Enchantment>> source)
    {
        var enchantments = SelectEnchantment(random, itemStack, enchantmentCost, source);
        var result = itemStack;
        if (result.GetItem().Id.Path == "book")
        {
            var bookItem = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("enchanted_book"));
            if (bookItem is not null) result = result.TransmuteCopy(bookItem, result.GetCount());
        }
        foreach (var enchantment in enchantments) Enchant(result, enchantment.Enchantment, enchantment.Level);
        return result;
    }

    //SelectEnchantment rolls the compatible enchantment list for one cost, maps to vanilla selectEnchantment
    public static List<EnchantmentInstance> SelectEnchantment(RandomSource random, ItemStack itemStack,
        int enchantmentCost, IEnumerable<Holder<NacreCraft.Registry.Enchantment>> source)
    {
        var results = new List<EnchantmentInstance>();
        if (itemStack.Get<object>(DataComponents.ENCHANTABLE) is not Enchantable enchantable) return results;
        enchantmentCost += 1 + random.NextInt(enchantable.Value / 4 + 1) + random.NextInt(enchantable.Value / 4 + 1);
        var randomSpan = (random.NextFloat() + random.NextFloat() - 1.0f) * 0.15f;
        var modifiedCost = Mth.Clamp((int)MathF.Round(enchantmentCost + enchantmentCost * randomSpan), 1, int.MaxValue);
        var available = GetAvailableEnchantmentResults(modifiedCost, itemStack, source);
        if (available.Count == 0) return results;
        var first = WeightedRandom.GetRandomItem(random, available, instance => instance.Weight);
        if (first is not null) results.Add(first);
        while (random.NextInt(50) <= modifiedCost)
        {
            if (results.Count > 0) FilterCompatibleEnchantments(available, results[^1]);
            if (available.Count == 0) break;
            var next = WeightedRandom.GetRandomItem(random, available, instance => instance.Weight);
            if (next is not null) results.Add(next);
            modifiedCost /= 2;
        }
        return results;
    }

    //FilterCompatibleEnchantments removes candidates incompatible with the chosen enchantment, maps to vanilla filterCompatibleEnchantments
    public static void FilterCompatibleEnchantments(List<EnchantmentInstance> enchantments, EnchantmentInstance target)
        => enchantments.RemoveAll(candidate => !Enchantment.AreCompatible(target.Enchantment, candidate.Enchantment));

    //IsEnchantmentCompatible whether the target is compatible with all existing enchantments, maps to vanilla isEnchantmentCompatible
    public static bool IsEnchantmentCompatible(IEnumerable<Holder<NacreCraft.Registry.Enchantment>> enchantments,
        Holder<NacreCraft.Registry.Enchantment> target)
    {
        foreach (var existing in enchantments)
            if (!Enchantment.AreCompatible(existing, target)) return false;
        return true;
    }

    //GetAvailableEnchantmentResults all enchantment levels whose cost range contains the value, maps to vanilla getAvailableEnchantmentResults
    public static List<EnchantmentInstance> GetAvailableEnchantmentResults(int value, ItemStack itemStack,
        IEnumerable<Holder<NacreCraft.Registry.Enchantment>> source)
    {
        var results = new List<EnchantmentInstance>();
        var isBook = itemStack.GetItem().Id.Path == "book";
        foreach (var holder in source)
        {
            if (holder.Value is not Enchantment enchantment) continue;
            if (!enchantment.IsPrimaryItem(itemStack) && !isBook) continue;
            for (var level = enchantment.GetMaxLevel(); level >= enchantment.GetMinLevel(); level--)
            {
                if (value < enchantment.GetMinCost(level) || value > enchantment.GetMaxCost(level)) continue;
                results.Add(new EnchantmentInstance(holder, level));
                break;
            }
        }
        return results;
    }
}
