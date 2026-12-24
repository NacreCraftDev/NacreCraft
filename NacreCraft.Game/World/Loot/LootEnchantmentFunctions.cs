using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Game.World.Items.Enchanting;
using NacreCraft.Registry;
using GameEnchantment = NacreCraft.Game.World.Items.Enchanting.Enchantment;
using RegistryEnchantment = NacreCraft.Registry.Enchantment;

namespace NacreCraft.Game.World.Loot;

//LootEnchantmentFunctions shared enchantment component application for trial chamber loot functions
internal static class LootEnchantmentFunctions
{
    private static DataComponentType<object> EnchantmentComponentType(ItemStack stack)
        => stack.GetItem().Id.Path == "enchanted_book"
            ? DataComponents.STORED_ENCHANTMENTS
            : DataComponents.ENCHANTMENTS;

    public static ItemStack SetEnchantments(ItemStack stack, LootContext context,
        IReadOnlyDictionary<Holder<RegistryEnchantment>, NumberProvider> enchantments, bool add)
    {
        if (stack.IsEmpty()) return stack;
        if (stack.GetItem().Id.Path == "book") stack = ConvertBook(stack);
        var componentType = EnchantmentComponentType(stack);
        var levels = new Dictionary<Holder<RegistryEnchantment>, int>();
        if (add && stack.Get<object>(componentType) is ItemEnchantments existing)
            foreach (var (enchantment, level) in existing.Levels)
                levels[enchantment] = level;
        foreach (var (enchantment, provider) in enchantments)
        {
            var value = provider.GetInt(context);
            var level = add
                ? Math.Clamp((levels.TryGetValue(enchantment, out var current) ? current : 0) + value, 0,
                    ItemEnchantments.MaxLevel)
                : Math.Clamp(value, 0, ItemEnchantments.MaxLevel);
            if (level > 0) levels[enchantment] = level;
            else levels.Remove(enchantment);
        }
        stack.Set<object>(componentType, new ItemEnchantments(levels));
        return stack;
    }

    private static ItemStack ConvertBook(ItemStack stack)
    {
        var book = BuiltInRegistries.ITEM.GetValue(Identifier.WithDefaultNamespace("enchanted_book"));
        return book is null ? stack : stack.TransmuteCopy(book, stack.GetCount());
    }

    public static ItemStack Enchant(ItemStack stack, LootContext context,
        Optional<HolderSet<RegistryEnchantment>> options, bool onlyCompatible,
        bool includeAdditionalCostComponent, int? levels, bool weighted)
    {
        if (stack.IsEmpty()) return stack;
        if (levels is <= 0) return stack;
        var wasBook = stack.GetItem().Id.Path == "book";
        if (wasBook) stack = ConvertBook(stack);

        var eligible = new List<(Holder<RegistryEnchantment> Holder, GameEnchantment Definition,
            int MinLevel, int MaxLevel)>();
        var pool = options.IsPresent && options.Get().IsBound
            ? (IEnumerable<Holder<RegistryEnchantment>>)options.Get()
            : BuiltInRegistries.ENCHANTMENT.ListElements();
        foreach (var holder in pool)
        {
            if (holder.Value is not GameEnchantment definition) continue;
            if (onlyCompatible && !wasBook && !IsSupported(stack, definition)) continue;
            var maxLevel = Math.Max(1, definition.Definition.MaxLevel);
            if (levels is { } budget)
            {
                if (budget <= 0) return stack;
                if (!HasEnchantmentLevelForBudget(definition.Definition, budget, maxLevel)) continue;
            }
            eligible.Add((holder, definition, 1, maxLevel));
        }
        if (eligible.Count == 0) return stack;

        var chosen = eligible[0];
        if (weighted)
        {
            var totalWeight = 0;
            foreach (var entry in eligible) totalWeight += Math.Max(1, entry.Definition.Definition.Weight);
            if (totalWeight <= 0) return stack;
            var roll = context.Random.NextInt(totalWeight);
            foreach (var entry in eligible)
            {
                roll -= Math.Max(1, entry.Definition.Definition.Weight);
                if (roll < 0)
                {
                    chosen = entry;
                    break;
                }
            }
        }
        else
        {
            chosen = eligible[context.Random.NextInt(eligible.Count)];
        }

        var enchantmentLevel = levels is { } levelBudget
            ? PickLevelForBudget(chosen.Definition.Definition, levelBudget, chosen.MaxLevel, context.Random)
            : context.Random.NextInt(chosen.MaxLevel) + 1;
        if (enchantmentLevel <= 0) return stack;

        var componentType = EnchantmentComponentType(stack);
        var existing = stack.Get<object>(componentType) is ItemEnchantments currentEnchantments
            ? new Dictionary<Holder<RegistryEnchantment>, int>(currentEnchantments.Levels)
            : new Dictionary<Holder<RegistryEnchantment>, int>();
        existing[chosen.Holder] = enchantmentLevel;
        stack.Set<object>(componentType, new ItemEnchantments(existing));
        if (includeAdditionalCostComponent
            && context.HasParameter(LootContextParams.AdditionalCostComponentAllowed))
        {
            var cost = levels is { } budget
                ? budget
                : 2 + context.Random.NextInt(5 + enchantmentLevel * 10) + 3 * enchantmentLevel;
            stack.Set<object>(DataComponents.ADDITIONAL_TRADE_COST, cost);
        }
        return stack;
    }

    private static bool HasEnchantmentLevelForBudget(EnchantmentDefinition definition, int budget, int maxLevel)
    {
        for (var level = 1; level <= maxLevel; level++)
            if (definition.MinCost.Calculate(level) <= budget && budget <= definition.MaxCost.Calculate(level))
                return true;
        return false;
    }

    private static int PickLevelForBudget(EnchantmentDefinition definition, int budget, int maxLevel,
        NacreCraft.Util.Random.RandomSource random)
    {
        var valid = new List<int>();
        for (var level = 1; level <= maxLevel; level++)
            if (definition.MinCost.Calculate(level) <= budget && budget <= definition.MaxCost.Calculate(level))
                valid.Add(level);
        if (valid.Count == 0) return 0;
        return valid[random.NextInt(valid.Count)];
    }

    private static bool IsSupported(ItemStack stack, GameEnchantment enchantment)
    {
        var itemHolder = stack.GetTypeHolder();
        if (itemHolder is null) return false;
        return enchantment.Definition.PrimaryItems.IsPresent
            ? enchantment.Definition.PrimaryItems.Get().Contains(itemHolder)
            : enchantment.Definition.SupportedItems.Contains(itemHolder);
    }
}
