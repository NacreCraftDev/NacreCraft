using NacreCraft.Game.World.Crafting.Display;
using NacreCraft.Network;

namespace NacreCraft.Game.Network.Protocol.Game;

//ClientboundRecipeBookRemovePacket recipe book remove packet, maps to vanilla ClientboundRecipeBookRemovePacket
//Field: Recipes(List<RecipeDisplayId>); legacy List<int> is still accepted on encode for source compatibility
public sealed record ClientboundRecipeBookRemovePacket(object Recipes) : Packet<ClientGamePacketListener>
{
    public static StreamCodec<RegistryFriendlyByteBuf, ClientboundRecipeBookRemovePacket> StreamCodec { get; } =
        new RecipeBookRemoveCodec();

    public PacketType<ClientGamePacketListener> Type => GamePacketTypes.ClientboundRecipeBookRemove;

    public void Handle(ClientGamePacketListener handler) => handler.HandleRecipeBookRemove(this);

    //Typed constructor overload
    public ClientboundRecipeBookRemovePacket(IReadOnlyList<RecipeDisplayId> recipes) : this((object)recipes)
    {
    }

    //Legacy int list constructor
    public ClientboundRecipeBookRemovePacket(IReadOnlyList<int> recipes) : this((object)recipes)
    {
    }

    //RecipeIds typed view of Recipes, null when a legacy int list is held
    public IReadOnlyList<RecipeDisplayId>? RecipeIds => Recipes as IReadOnlyList<RecipeDisplayId>;

    private sealed class RecipeBookRemoveCodec : StreamCodec<RegistryFriendlyByteBuf, ClientboundRecipeBookRemovePacket>
    {
        //RecipeDisplayId is a bare VAR_INT index
        public ClientboundRecipeBookRemovePacket Decode(RegistryFriendlyByteBuf buf)
        {
            var count = buf.ReadVarInt();
            if (count < 0) throw new InvalidOperationException($"Invalid recipe book remove count {count}");
            var recipes = new List<RecipeDisplayId>(Math.Min(count, 65536));
            for (var i = 0; i < count; i++) recipes.Add(new RecipeDisplayId(buf.ReadVarInt()));
            return new ClientboundRecipeBookRemovePacket((object)recipes);
        }

        public void Encode(RegistryFriendlyByteBuf buf, ClientboundRecipeBookRemovePacket value)
        {
            switch (value.Recipes)
            {
                case IReadOnlyList<RecipeDisplayId> typed:
                    buf.WriteVarInt(typed.Count);
                    foreach (var recipe in typed) buf.WriteVarInt(recipe.Index);
                    return;
                case IReadOnlyList<int> legacy:
                    buf.WriteVarInt(legacy.Count);
                    foreach (var recipe in legacy) buf.WriteVarInt(recipe);
                    return;
                case IEnumerable<RecipeDisplayId> enumerable:
                {
                    var list = enumerable.ToList();
                    buf.WriteVarInt(list.Count);
                    foreach (var recipe in list) buf.WriteVarInt(recipe.Index);
                    return;
                }
                default:
                    throw new InvalidOperationException($"Unsupported recipe book remove payload {value.Recipes?.GetType()}");
            }
        }
    }
}
