using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Items.Component;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items.Slots;

//ContainerComponentManipulator reads, replaces and modifies the stored items of a container component
//Maps to vanilla net.minecraft.world.level.storage.loot.ContainerComponentManipulator
public interface ContainerComponentManipulator
{
    string ComponentId { get; }

    IEnumerable<ItemStack> GetContents(ItemStack stack);

    //SetContents replaces the component contents from a stream of stacks, maps to vanilla setContents
    void SetContents(ItemStack stack, IEnumerable<ItemStack> contents);

    //ModifyItems applies a stack transform to every present component entry, maps to vanilla modifyItems
    void ModifyItems(ItemStack stack, Func<ItemStack, ItemStack> modifier);
}

//ContainerComponentManipulators the built-in manipulators and their id codec, maps to vanilla ContainerComponentManipulators
public static class ContainerComponentManipulators
{
    public static readonly ContainerComponentManipulator CONTAINER = new ContainerManipulator();
    public static readonly ContainerComponentManipulator BUNDLE_CONTENTS = new BundleManipulator();
    public static readonly ContainerComponentManipulator CHARGED_PROJECTILES = new ChargedProjectilesManipulator();

    public static readonly IReadOnlyList<ContainerComponentManipulator> All =
        new[] { CONTAINER, BUNDLE_CONTENTS, CHARGED_PROJECTILES };

    //CODEC dispatch by component id, maps to vanilla CODEC
    public static readonly Codec<ContainerComponentManipulator> CODEC = Codecs.String.ComapFlatMap(
        name => ById(name) is { } manipulator
            ? DataResult<ContainerComponentManipulator>.Success(manipulator)
            : DataResult<ContainerComponentManipulator>.Error(() => $"No items in component: {name}"),
        manipulator => manipulator.ComponentId);

    private static ContainerComponentManipulator? ById(string name)
    {
        var id = Identifier.TryParse(name);
        if (id is null) return null;
        foreach (var manipulator in All)
            if (Identifier.TryParse(manipulator.ComponentId) is { } candidate && candidate == id.Value)
                return manipulator;
        return null;
    }

    //ApplyModifier applies a non-empty-only modifier capped to the stack limit, shared by all manipulators
    private static ItemStack ApplyModifier(ItemStack current, Func<ItemStack, ItemStack> modifier)
    {
        if (current.IsEmpty()) return current;
        var modified = modifier(current);
        modified.LimitSize(modified.GetMaxStackSize());
        return modified;
    }

    private sealed class ContainerManipulator : ContainerComponentManipulator
    {
        public string ComponentId => "minecraft:container";

        public IEnumerable<ItemStack> GetContents(ItemStack stack)
            => stack.Get<object>(DataComponents.CONTAINER) is ItemContainerContents contents
                ? contents.AllItemsCopyStream()
                : Enumerable.Empty<ItemStack>();

        public void SetContents(ItemStack stack, IEnumerable<ItemStack> contents)
            => stack.Set<object>(DataComponents.CONTAINER, ItemContainerContents.FromItems(contents.ToList()));

        public void ModifyItems(ItemStack stack, Func<ItemStack, ItemStack> modifier)
        {
            if (stack.Get<object>(DataComponents.CONTAINER) is not ItemContainerContents contents) return;
            var modified = contents.AllItemsCopyStream().Select(item => ApplyModifier(item, modifier));
            SetContents(stack, modified);
        }
    }

    private sealed class BundleManipulator : ContainerComponentManipulator
    {
        public string ComponentId => "minecraft:bundle_contents";

        public IEnumerable<ItemStack> GetContents(ItemStack stack)
            => stack.Get<object>(DataComponents.BUNDLE_CONTENTS) is BundleContents contents
                ? contents.ItemCopyStream()
                : Enumerable.Empty<ItemStack>();

        public void SetContents(ItemStack stack, IEnumerable<ItemStack> contents)
        {
            var current = stack.Get<object>(DataComponents.BUNDLE_CONTENTS) as BundleContents
                          ?? BundleContents.Empty;
            var mutable = new BundleContents.Mutable(current).ClearItems();
            foreach (var content in contents) mutable.TryInsert(content);
            stack.Set<object>(DataComponents.BUNDLE_CONTENTS, mutable.ToImmutable());
        }

        public void ModifyItems(ItemStack stack, Func<ItemStack, ItemStack> modifier)
        {
            if (stack.Get<object>(DataComponents.BUNDLE_CONTENTS) is not BundleContents contents) return;
            var modified = contents.ItemCopyStream().Select(item => ApplyModifier(item, modifier));
            SetContents(stack, modified);
        }
    }

    private sealed class ChargedProjectilesManipulator : ContainerComponentManipulator
    {
        public string ComponentId => "minecraft:charged_projectiles";

        public IEnumerable<ItemStack> GetContents(ItemStack stack)
            => stack.Get<object>(DataComponents.CHARGED_PROJECTILES) is ChargedProjectiles contents
                ? contents.Items.Select(template => template.Create())
                : Enumerable.Empty<ItemStack>();

        public void SetContents(ItemStack stack, IEnumerable<ItemStack> contents)
            => stack.Set<object>(DataComponents.CHARGED_PROJECTILES, ChargedProjectiles.OfNonEmpty(contents.ToList()));

        public void ModifyItems(ItemStack stack, Func<ItemStack, ItemStack> modifier)
        {
            if (stack.Get<object>(DataComponents.CHARGED_PROJECTILES) is not ChargedProjectiles contents) return;
            var modified = contents.Items.Select(template => ApplyModifier(template.Create(), modifier));
            SetContents(stack, modified);
        }
    }
}
