using NacreCraft.Game.World.Items;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Crafting.Display;

//RecipeDisplayType recipe display type descriptor, maps to vanilla net.minecraft.world.item.crafting.display.RecipeDisplay.Type
//Each built-in display kind owns a registry id and the payload codec used inside the RecipeDisplay dispatch stream
public sealed class RecipeDisplayType : NacreCraft.Registry.RecipeDisplayType<object>
{
    private readonly Action<RegistryFriendlyByteBuf, RecipeDisplay> _encode;
    private readonly Func<RegistryFriendlyByteBuf, RecipeDisplay> _decode;

    public RecipeDisplayType(Identifier id, Action<RegistryFriendlyByteBuf, RecipeDisplay> encode,
        Func<RegistryFriendlyByteBuf, RecipeDisplay> decode)
    {
        Id = id;
        _encode = encode;
        _decode = decode;
    }

    public Identifier Id { get; }

    public void Encode(RegistryFriendlyByteBuf buf, RecipeDisplay display) => _encode(buf, display);

    public RecipeDisplay Decode(RegistryFriendlyByteBuf buf) => _decode(buf);

    public override string ToString() => Id.ToString();
}

//RecipeDisplay how a recipe is shown and placed from the recipe book, maps to vanilla net.minecraft.world.item.crafting.display.RecipeDisplay
public abstract class RecipeDisplay
{
    public static readonly StreamCodec<RegistryFriendlyByteBuf, RecipeDisplay> StreamCodec = new RecipeDisplayStreamCodec();

    public abstract SlotDisplay Result { get; }

    public abstract SlotDisplay CraftingStation { get; }

    public abstract RecipeDisplayType Type { get; }

    //ResultStacks concrete stacks shown as the result
    public IReadOnlyList<ItemStack> ResultStacks()
        => Result.ResolveForStacks().ToList();
}

//ShapedCraftingRecipeDisplay display of a shaped crafting recipe, maps to vanilla ShapedCraftingRecipeDisplay
public sealed class ShapedCraftingRecipeDisplay : RecipeDisplay
{
    public static readonly RecipeDisplayType DisplayType = new(
        Identifier.WithDefaultNamespace("crafting_shaped"),
        (buf, display) =>
        {
            var shaped = (ShapedCraftingRecipeDisplay)display;
            buf.WriteVarInt(shaped.Width);
            buf.WriteVarInt(shaped.Height);
            RecipeDisplayStreamHelper.WriteSlotList(buf, shaped.Ingredients);
            SlotDisplay.StreamCodec.Encode(buf, shaped.Result);
            SlotDisplay.StreamCodec.Encode(buf, shaped.CraftingStation);
        },
        buf =>
        {
            var width = buf.ReadVarInt();
            var height = buf.ReadVarInt();
            var ingredients = RecipeDisplayStreamHelper.ReadSlotList(buf);
            var result = SlotDisplay.StreamCodec.Decode(buf);
            var station = SlotDisplay.StreamCodec.Decode(buf);
            return new ShapedCraftingRecipeDisplay(width, height, ingredients, result, station);
        });

    public ShapedCraftingRecipeDisplay(int width, int height, IReadOnlyList<SlotDisplay> ingredients,
        SlotDisplay result, SlotDisplay craftingStation)
    {
        if (ingredients.Count != width * height)
            throw new ArgumentException("Invalid shaped recipe display contents", nameof(ingredients));
        Width = width;
        Height = height;
        Ingredients = ingredients;
        Result = result;
        CraftingStation = craftingStation;
    }

    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<SlotDisplay> Ingredients { get; }
    public override SlotDisplay Result { get; }
    public override SlotDisplay CraftingStation { get; }
    public override RecipeDisplayType Type => DisplayType;
}

//ShapelessCraftingRecipeDisplay display of a shapeless crafting recipe, maps to vanilla ShapelessCraftingRecipeDisplay
public sealed class ShapelessCraftingRecipeDisplay : RecipeDisplay
{
    public static readonly RecipeDisplayType DisplayType = new(
        Identifier.WithDefaultNamespace("crafting_shapeless"),
        (buf, display) =>
        {
            var shapeless = (ShapelessCraftingRecipeDisplay)display;
            RecipeDisplayStreamHelper.WriteSlotList(buf, shapeless.Ingredients);
            SlotDisplay.StreamCodec.Encode(buf, shapeless.Result);
            SlotDisplay.StreamCodec.Encode(buf, shapeless.CraftingStation);
        },
        buf =>
        {
            var ingredients = RecipeDisplayStreamHelper.ReadSlotList(buf);
            var result = SlotDisplay.StreamCodec.Decode(buf);
            var station = SlotDisplay.StreamCodec.Decode(buf);
            return new ShapelessCraftingRecipeDisplay(ingredients, result, station);
        });

    public ShapelessCraftingRecipeDisplay(IReadOnlyList<SlotDisplay> ingredients, SlotDisplay result,
        SlotDisplay craftingStation)
    {
        Ingredients = ingredients;
        Result = result;
        CraftingStation = craftingStation;
    }

    public IReadOnlyList<SlotDisplay> Ingredients { get; }
    public override SlotDisplay Result { get; }
    public override SlotDisplay CraftingStation { get; }
    public override RecipeDisplayType Type => DisplayType;
}

//FurnaceRecipeDisplay display of a cooking recipe, maps to vanilla FurnaceRecipeDisplay
public sealed class FurnaceRecipeDisplay : RecipeDisplay
{
    public static readonly RecipeDisplayType DisplayType = new(
        Identifier.WithDefaultNamespace("furnace"),
        (buf, display) =>
        {
            var furnace = (FurnaceRecipeDisplay)display;
            SlotDisplay.StreamCodec.Encode(buf, furnace.Ingredient);
            SlotDisplay.StreamCodec.Encode(buf, furnace.Fuel);
            SlotDisplay.StreamCodec.Encode(buf, furnace.Result);
            SlotDisplay.StreamCodec.Encode(buf, furnace.CraftingStation);
            buf.WriteVarInt(furnace.Duration);
            buf.WriteFloat(furnace.Experience);
        },
        buf =>
        {
            var ingredient = SlotDisplay.StreamCodec.Decode(buf);
            var fuel = SlotDisplay.StreamCodec.Decode(buf);
            var result = SlotDisplay.StreamCodec.Decode(buf);
            var station = SlotDisplay.StreamCodec.Decode(buf);
            var duration = buf.ReadVarInt();
            var experience = buf.ReadFloat();
            return new FurnaceRecipeDisplay(ingredient, fuel, result, station, duration, experience);
        });

    public FurnaceRecipeDisplay(SlotDisplay ingredient, SlotDisplay fuel, SlotDisplay result,
        SlotDisplay craftingStation, int duration, float experience)
    {
        Ingredient = ingredient;
        Fuel = fuel;
        Result = result;
        CraftingStation = craftingStation;
        Duration = duration;
        Experience = experience;
    }

    public SlotDisplay Ingredient { get; }
    public SlotDisplay Fuel { get; }
    public override SlotDisplay Result { get; }
    public override SlotDisplay CraftingStation { get; }
    public int Duration { get; }
    public float Experience { get; }
    public override RecipeDisplayType Type => DisplayType;
}

//StonecutterRecipeDisplay display of a stonecutter recipe, maps to vanilla StonecutterRecipeDisplay
public sealed class StonecutterRecipeDisplay : RecipeDisplay
{
    public static readonly RecipeDisplayType DisplayType = new(
        Identifier.WithDefaultNamespace("stonecutter"),
        (buf, display) =>
        {
            var stonecutter = (StonecutterRecipeDisplay)display;
            SlotDisplay.StreamCodec.Encode(buf, stonecutter.Input);
            SlotDisplay.StreamCodec.Encode(buf, stonecutter.Result);
            SlotDisplay.StreamCodec.Encode(buf, stonecutter.CraftingStation);
        },
        buf =>
        {
            var input = SlotDisplay.StreamCodec.Decode(buf);
            var result = SlotDisplay.StreamCodec.Decode(buf);
            var station = SlotDisplay.StreamCodec.Decode(buf);
            return new StonecutterRecipeDisplay(input, result, station);
        });

    public StonecutterRecipeDisplay(SlotDisplay input, SlotDisplay result, SlotDisplay craftingStation)
    {
        Input = input;
        Result = result;
        CraftingStation = craftingStation;
    }

    public SlotDisplay Input { get; }
    public override SlotDisplay Result { get; }
    public override SlotDisplay CraftingStation { get; }
    public override RecipeDisplayType Type => DisplayType;
}

//SmithingRecipeDisplay display of a smithing recipe, maps to vanilla SmithingRecipeDisplay
public sealed class SmithingRecipeDisplay : RecipeDisplay
{
    public static readonly RecipeDisplayType DisplayType = new(
        Identifier.WithDefaultNamespace("smithing"),
        (buf, display) =>
        {
            var smithing = (SmithingRecipeDisplay)display;
            SlotDisplay.StreamCodec.Encode(buf, smithing.Template);
            SlotDisplay.StreamCodec.Encode(buf, smithing.Base);
            SlotDisplay.StreamCodec.Encode(buf, smithing.Addition);
            SlotDisplay.StreamCodec.Encode(buf, smithing.Result);
            SlotDisplay.StreamCodec.Encode(buf, smithing.CraftingStation);
        },
        buf =>
        {
            var template = SlotDisplay.StreamCodec.Decode(buf);
            var @base = SlotDisplay.StreamCodec.Decode(buf);
            var addition = SlotDisplay.StreamCodec.Decode(buf);
            var result = SlotDisplay.StreamCodec.Decode(buf);
            var station = SlotDisplay.StreamCodec.Decode(buf);
            return new SmithingRecipeDisplay(template, @base, addition, result, station);
        });

    public SmithingRecipeDisplay(SlotDisplay template, SlotDisplay @base, SlotDisplay addition,
        SlotDisplay result, SlotDisplay craftingStation)
    {
        Template = template;
        Base = @base;
        Addition = addition;
        Result = result;
        CraftingStation = craftingStation;
    }

    public SlotDisplay Template { get; }
    public SlotDisplay Base { get; }
    public SlotDisplay Addition { get; }
    public override SlotDisplay Result { get; }
    public override SlotDisplay CraftingStation { get; }
    public override RecipeDisplayType Type => DisplayType;
}

//RecipeDisplayStreamCodec dispatches on the recipe display type registry id, maps to vanilla RecipeDisplay.STREAM_CODEC
internal sealed class RecipeDisplayStreamCodec : StreamCodec<RegistryFriendlyByteBuf, RecipeDisplay>
{
    public RecipeDisplay Decode(RegistryFriendlyByteBuf buf)
    {
        var typeId = buf.ReadVarInt();
        var type = buf.Lookup(Registries.RECIPE_DISPLAY).ByIdOrThrow(typeId);
        if (type is not RecipeDisplayType displayType)
            throw new InvalidOperationException($"Unknown recipe display type id {typeId}");
        return displayType.Decode(buf);
    }

    public void Encode(RegistryFriendlyByteBuf buf, RecipeDisplay value)
    {
        var registry = buf.Lookup(Registries.RECIPE_DISPLAY);
        buf.WriteVarInt(registry.GetIdOrThrow(value.Type));
        value.Type.Encode(buf, value);
    }
}

//RecipeDisplayStreamHelper list helpers shared by display codecs
internal static class RecipeDisplayStreamHelper
{
    public static void WriteSlotList(RegistryFriendlyByteBuf buf, IReadOnlyList<SlotDisplay> slots)
    {
        buf.WriteVarInt(slots.Count);
        foreach (var slot in slots) SlotDisplay.StreamCodec.Encode(buf, slot);
    }

    public static IReadOnlyList<SlotDisplay> ReadSlotList(RegistryFriendlyByteBuf buf)
    {
        var count = buf.ReadVarInt();
        if (count < 0) throw new InvalidOperationException($"Invalid slot display list size {count}");
        var list = new List<SlotDisplay>(Math.Min(count, 65536));
        for (var i = 0; i < count; i++) list.Add(SlotDisplay.StreamCodec.Decode(buf));
        return list;
    }
}

//RecipeDisplays registration of the built-in recipe display types in vanilla order, maps to vanilla RecipeDisplays
public static class RecipeDisplays
{
    private static bool _registered;

    public static void Bootstrap()
    {
        if (_registered) return;
        _registered = true;
        //Registration order matches vanilla RecipeDisplays.bootstrap so registry ids line up
        Register(ShapelessCraftingRecipeDisplay.DisplayType);
        Register(ShapedCraftingRecipeDisplay.DisplayType);
        Register(FurnaceRecipeDisplay.DisplayType);
        Register(StonecutterRecipeDisplay.DisplayType);
        Register(SmithingRecipeDisplay.DisplayType);
    }

    private static void Register(RecipeDisplayType type)
    {
        if (BuiltInRegistries.RECIPE_DISPLAY.ContainsKey(type.Id)) return;
        Registry<NacreCraft.Registry.RecipeDisplayType<object>>.Register(BuiltInRegistries.RECIPE_DISPLAY, type.Id, type);
    }
}
