using NacreCraft.Game.World.Crafting;
using NacreCraft.Network;
using NacreCraft.Registry;

namespace NacreCraft.Game.Network.Protocol.Game;

//ClientboundUpdateRecipesPacket recipes update packet, maps to vanilla ClientboundUpdateRecipesPacket
//ItemSets holds List<RecipePropertySetData>; StonecutterRecipes holds a typed SelectableRecipe.SingleInputSet, legacy raw byte[] is still accepted on encode
public sealed record ClientboundUpdateRecipesPacket(object ItemSets, object StonecutterRecipes) : Packet<ClientGamePacketListener>
{
    public static StreamCodec<RegistryFriendlyByteBuf, ClientboundUpdateRecipesPacket> StreamCodec { get; } =
        new UpdateRecipesCodec();

    public PacketType<ClientGamePacketListener> Type => GamePacketTypes.ClientboundUpdateRecipes;

    public void Handle(ClientGamePacketListener handler) => handler.HandleUpdateRecipes(this);

    //Typed constructor overload
    public ClientboundUpdateRecipesPacket(IReadOnlyList<RecipePropertySetData> itemSets,
        SelectableRecipe.SingleInputSet stonecutterRecipes) : this((object)itemSets, (object)stonecutterRecipes)
    {
    }

    //Construct from live property sets, converting item holders to their registry ids
    public ClientboundUpdateRecipesPacket(IReadOnlyDictionary<Identifier, RecipePropertySet> itemSets,
        SelectableRecipe.SingleInputSet stonecutterRecipes) : this(ToData(itemSets), stonecutterRecipes)
    {
    }

    private static IReadOnlyList<RecipePropertySetData> ToData(
        IReadOnlyDictionary<Identifier, RecipePropertySet> itemSets)
    {
        var result = new List<RecipePropertySetData>(itemSets.Count);
        foreach (var (key, set) in itemSets)
        {
            var itemIds = new List<int>();
            foreach (var holder in set.Items)
                itemIds.Add(BuiltInRegistries.ITEM.GetId(holder.Value));
            result.Add(new RecipePropertySetData(key, itemIds));
        }
        return result;
    }

    //ItemSetList typed view of ItemSets
    public IReadOnlyList<RecipePropertySetData>? ItemSetList => ItemSets as IReadOnlyList<RecipePropertySetData>;

    //StonecutterRecipeSet typed view of StonecutterRecipes
    public SelectableRecipe.SingleInputSet? StonecutterRecipeSet
        => StonecutterRecipes as SelectableRecipe.SingleInputSet;

    private sealed class UpdateRecipesCodec : StreamCodec<RegistryFriendlyByteBuf, ClientboundUpdateRecipesPacket>
    {
        public ClientboundUpdateRecipesPacket Decode(RegistryFriendlyByteBuf buf)
        {
            var count = buf.ReadVarInt();
            if (count < 0) throw new InvalidOperationException($"Invalid recipe property set count {count}");
            var itemSets = new List<RecipePropertySetData>(Math.Min(count, 65536));
            for (var i = 0; i < count; i++)
            {
                var key = buf.ReadIdentifier();
                //RecipePropertySet is a list of item registry ids
                var itemCount = buf.ReadVarInt();
                if (itemCount < 0) throw new InvalidOperationException($"Invalid recipe property item count {itemCount}");
                var items = new List<int>(Math.Min(itemCount, 65536));
                for (var j = 0; j < itemCount; j++) items.Add(buf.ReadVarInt());
                itemSets.Add(new RecipePropertySetData(key, items));
            }
            var stonecutter = SelectableRecipe.SingleInputSet.NoRecipeCodec.Decode(buf);
            return new ClientboundUpdateRecipesPacket((object)itemSets, (object)stonecutter);
        }

        public void Encode(RegistryFriendlyByteBuf buf, ClientboundUpdateRecipesPacket value)
        {
            IReadOnlyList<RecipePropertySetData> itemSets = value.ItemSets switch
            {
                IReadOnlyList<RecipePropertySetData> list => list,
                IEnumerable<RecipePropertySetData> enumerable => enumerable.ToList(),
                _ => throw new InvalidOperationException($"Unsupported recipe property sets payload {value.ItemSets?.GetType()}"),
            };
            buf.WriteVarInt(itemSets.Count);
            foreach (var set in itemSets)
            {
                buf.WriteIdentifier(set.Key);
                buf.WriteVarInt(set.ItemIds.Count);
                foreach (var item in set.ItemIds) buf.WriteVarInt(item);
            }
            switch (value.StonecutterRecipes)
            {
                case SelectableRecipe.SingleInputSet set:
                    SelectableRecipe.SingleInputSet.NoRecipeCodec.Encode(buf, set);
                    return;
                case byte[] legacy:
                    buf.WriteBytes(legacy);
                    return;
                default:
                    throw new InvalidOperationException(
                        $"Unsupported stonecutter recipes payload {value.StonecutterRecipes?.GetType()}");
            }
        }
    }
}

//RecipePropertySetData one property set keyed by its registry identifier
public sealed record RecipePropertySetData(Identifier Key, List<int> ItemIds);
