using NacreCraft.Codec;
using NacreCraft.Game.World.Items;
using NacreCraft.Game.World.Level.LevelGen.BlockPredicates;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting;

//Ingredient recipe ingredient, maps to vanilla net.minecraft.world.item.crafting.Ingredient
//Internally just a set of items; matching checks whether the input item is in the set, which can come from an item list or an item tag
public sealed class Ingredient
{
    //Codec JSON form is a single item id string or an id array, a # prefix is a tag reference
    public static readonly Codec<Ingredient> Codec = new IngredientCodec();

    //StreamCodec network form, maps to vanilla Ingredient.CONTENTS_STREAM_CODEC
    //A named tag set writes 0 followed by its location; a direct list writes size+1 followed by item holder ids
    public static readonly StreamCodec<RegistryFriendlyByteBuf, Ingredient> StreamCodec = new IngredientStreamCodec();

    //OptionalStreamCodec optional ingredient form where an empty direct set means absent, maps to vanilla OPTIONAL_CONTENTS_STREAM_CODEC
    public static readonly StreamCodec<RegistryFriendlyByteBuf, Optional<Ingredient>> OptionalStreamCodec =
        new OptionalIngredientStreamCodec();

    private readonly HolderSet<Item> _values;

    public Ingredient(HolderSet<Item> values)
    {
        //A direct list must be non-empty and must not contain air; tag references only bind at load time so their contents cannot be checked here
        if (values.UnwrapKey() is null)
        {
            if (values.Size == 0) throw new InvalidOperationException("recipe ingredient cannot be empty");
            foreach (var holder in values)
                if (ReferenceEquals(holder.Value, NacreCraft.Game.World.Items.Items.AIR))
                    throw new InvalidOperationException("recipe ingredient cannot contain air");
        }
        _values = values;
    }

    //Values ingredient item set
    public HolderSet<Item> Values => _values;

    //IsEmpty whether the set is empty
    public bool IsEmpty => _values.Size == 0;

    //Matches whether the input item belongs to this ingredient, maps to vanilla ItemStack.is(HolderSet)
    public bool Matches(ItemStack stack)
        => stack.GetTypeHolder() is { } holder && _values.Contains(holder);

    //Of builds an ingredient from a single item
    public static Ingredient Of(Item item)
        => new(new DirectHolderSet<Item>(new[] { item.BuiltInRegistryHolder }));

    //OfItemStack builds an ingredient from an item stack, throws for empty stacks
    public static Ingredient OfItemStack(ItemStack stack)
        => stack.GetTypeHolder() is { } holder
            ? new Ingredient(new DirectHolderSet<Item>(new[] { holder }))
            : throw new InvalidOperationException("an empty item stack cannot be a recipe ingredient");
}

//IngredientCodec ingredient codec, maps to the nonEmptyHolderSet wrapper of vanilla Ingredient.CODEC
//Reuses the registry element set codec to parse item ids and # tags
internal sealed class IngredientCodec : ScalarCodec<Ingredient>
{
    private static readonly RegistryHolderSetCodec<Item> Inner = new(BuiltInRegistries.ITEM);

    public override DataResult<Ingredient> Parse<U>(DynamicOps<U> ops, U input)
        => Inner.Parse(ops, input).FlatMap(set =>
        {
            try { return DataResult<Ingredient>.Success(new Ingredient(set)); }
            catch (InvalidOperationException e) { return DataResult<Ingredient>.Error(() => e.Message); }
        });

    public override DataResult<U> EncodeStart<U>(DynamicOps<U> ops, Ingredient value)
        => Inner.EncodeStart(ops, value.Values);
}

//IngredientStreamCodec network codec for a required ingredient, maps to vanilla Ingredient.CONTENTS_STREAM_CODEC
internal sealed class IngredientStreamCodec : StreamCodec<RegistryFriendlyByteBuf, Ingredient>
{
    public Ingredient Decode(RegistryFriendlyByteBuf buf)
    {
        var values = IngredientStreamHelper.DecodeHolderSet(buf);
        if (values.Size == 0) throw new InvalidOperationException("Ingredients can't be empty");
        return new Ingredient(values);
    }

    public void Encode(RegistryFriendlyByteBuf buf, Ingredient value)
    {
        if (value.Values.Size == 0) throw new InvalidOperationException("Ingredients can't be empty");
        IngredientStreamHelper.EncodeHolderSet(buf, value.Values);
    }
}

//OptionalIngredientStreamCodec network codec for an optional ingredient, maps to vanilla OPTIONAL_CONTENTS_STREAM_CODEC
internal sealed class OptionalIngredientStreamCodec : StreamCodec<RegistryFriendlyByteBuf, Optional<Ingredient>>
{
    public Optional<Ingredient> Decode(RegistryFriendlyByteBuf buf)
    {
        var values = IngredientStreamHelper.DecodeHolderSet(buf);
        return values.Size == 0 ? Optional<Ingredient>.Empty() : Optional<Ingredient>.Of(new Ingredient(values));
    }

    public void Encode(RegistryFriendlyByteBuf buf, Optional<Ingredient> value)
    {
        if (!value.IsPresent)
        {
            //An empty direct holder set is written as size 0 + 1
            buf.WriteVarInt(1);
            return;
        }
        IngredientStreamHelper.EncodeHolderSet(buf, value.Get().Values);
    }
}

//IngredientStreamHelper shared holder set wire format matching vanilla ByteBufCodecs.holderSet
internal static class IngredientStreamHelper
{
    private const int NamedSetMarker = 0;

    public static void EncodeHolderSet(RegistryFriendlyByteBuf buf, HolderSet<Item> values)
    {
        if (values.UnwrapKey() is { } tag)
        {
            buf.WriteVarInt(NamedSetMarker);
            buf.WriteIdentifier(tag.Location);
            return;
        }
        buf.WriteVarInt(values.Size + 1);
        for (var i = 0; i < values.Size; i++)
            ItemCodecs.StreamCodec.Encode(buf, values.Get(i));
    }

    public static HolderSet<Item> DecodeHolderSet(RegistryFriendlyByteBuf buf)
    {
        var count = buf.ReadVarInt() - 1;
        if (count == -1)
        {
            var location = buf.ReadIdentifier();
            var tag = TagKey<Item>.Create(Registries.ITEM, location);
            var registry = buf.Lookup(Registries.ITEM);
            return registry.Get(tag)
                ?? throw new InvalidOperationException($"Unknown item tag for ingredient: {location}");
        }
        if (count < 0) throw new InvalidOperationException($"Invalid ingredient holder set size {count}");
        var holders = new List<Holder<Item>>(Math.Min(count, 65536));
        for (var i = 0; i < count; i++)
            holders.Add(ItemCodecs.StreamCodec.Decode(buf));
        return new DirectHolderSet<Item>(holders);
    }
}
