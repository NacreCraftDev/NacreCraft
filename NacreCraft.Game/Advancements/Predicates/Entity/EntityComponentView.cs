using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Entity.Animal.Chicken;
using NacreCraft.Game.World.Entity.Animal.Cow;
using NacreCraft.Game.World.Entity.Animal.Frog;
using NacreCraft.Game.World.Entity.Animal.Sheep;
using NacreCraft.Game.World.Items;
using NacreCraft.Registry;

namespace NacreCraft.Game.Advancements.Predicates.Entity;

//EntityComponentView exposes the components an entity carries to component predicates
//Maps to the entity branch of vanilla Entity.get(DataComponentType), covering the custom name and frog variant used by entity predicates
internal sealed class EntityComponentView(NacreCraft.Registry.Entity entity) : DataComponentGetter
{
    public T? Get<T>(DataComponentType<T> type) where T : class
    {
        if (type is not DataComponentType<object> objectType) return null;
        object? value = null;
        if (ReferenceEquals(objectType, DataComponents.FROG_VARIANT) && entity is Frog frog)
            value = frog.GetVariant();
        else if (ReferenceEquals(objectType, DataComponents.CHICKEN_VARIANT) && entity is Chicken chicken)
            value = chicken.GetVariant();
        else if (ReferenceEquals(objectType, DataComponents.MOOSHROOM_VARIANT) && entity is MushroomCow mushroomCow)
            value = mushroomCow.GetVariant();
        else if (ReferenceEquals(objectType, DataComponents.SHEEP_COLOR) && entity is Sheep sheep)
            value = sheep.GetColor();
        else if (ReferenceEquals(objectType, DataComponents.CUSTOM_NAME) && entity.CustomName is { } name)
            value = NacreCraft.Network.Chat.Component.Literal(name);
        return value as T;
    }
}
