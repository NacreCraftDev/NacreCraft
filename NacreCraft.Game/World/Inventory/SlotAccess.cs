using NacreCraft.Game.Server;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Items;

namespace NacreCraft.Game.World.Inventory;

//SlotAccess a readable/writable slot reference, maps to vanilla net.minecraft.world.entity.SlotAccess
//The item command uses it to get and put items, inaccessible positions are uniformly represented by Null
public abstract class SlotAccess
{
    //Null inaccessible slot, reads as empty and writes always fail, maps to vanilla SlotAccess.NULL
    public static readonly SlotAccess Null = new NullAccess();

    //Get reads the current contents, returns ItemStack.Empty for an empty slot
    public abstract ItemStack Get();

    //Set writes contents back, returns whether the write succeeded
    public abstract bool Set(ItemStack stack);

    //ForContainer container slot, out of range gives an empty slot, maps to vanilla forContainer
    public static SlotAccess ForContainer(Container container, int index)
        => (uint)index < (uint)container.Size ? new ContainerAccess(container, index) : Null;

    //Of builds a slot access from a getter and setter, maps to vanilla SlotAccess.of
    public static SlotAccess Of(Func<ItemStack> getter, Action<ItemStack> setter)
        => new DelegateAccess(getter, setter);

    //ForEquipmentSlot exposes one equipment slot of a living entity, with an optional validator, maps to vanilla SlotAccess.forEquipmentSlot
    public static SlotAccess ForEquipmentSlot(LivingEntity entity, EquipmentSlot slot, Predicate<ItemStack>? validator = null)
        => new EquipmentAccess(entity, slot, validator);

    //ForPlayer resolves a player slot through the entity's SlotProvider, maps to vanilla Player.getSlot
    public static SlotAccess ForPlayer(ServerPlayer player, int slotId) => player.GetSlot(slotId) ?? Null;

    //NullAccess empty implementation
    private sealed class NullAccess : SlotAccess
    {
        public override ItemStack Get() => ItemStack.Empty;
        public override bool Set(ItemStack stack) => false;
    }

    //ContainerAccess container slot reference
    private sealed class ContainerAccess : SlotAccess
    {
        private readonly Container _container;
        private readonly int _index;

        public ContainerAccess(Container container, int index)
        {
            _container = container;
            _index = index;
        }

        public override ItemStack Get() => _container.GetItem(_index);

        public override bool Set(ItemStack stack)
        {
            _container.SetItem(_index, stack);
            _container.SetChanged();
            return true;
        }
    }

    //DelegateAccess getter/setter slot reference
    private sealed class DelegateAccess(Func<ItemStack> getter, Action<ItemStack> setter) : SlotAccess
    {
        public override ItemStack Get() => getter();

        public override bool Set(ItemStack stack)
        {
            setter(stack);
            return true;
        }
    }

    //EquipmentAccess living entity equipment slot reference with optional validation
    private sealed class EquipmentAccess(LivingEntity entity, EquipmentSlot slot, Predicate<ItemStack>? validator) : SlotAccess
    {
        public override ItemStack Get() => entity.GetItemBySlot(slot);

        public override bool Set(ItemStack stack)
        {
            if (validator is not null && !validator(stack)) return false;
            entity.SetItemSlot(slot, stack);
            return true;
        }
    }
}
