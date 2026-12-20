using NacreCraft.Game.World.Crafting.Display;
using NacreCraft.Network;

namespace NacreCraft.Game.Network.Protocol.Game;

//ClientboundPlaceGhostRecipePacket place ghost recipe packet, maps to vanilla ClientboundPlaceGhostRecipePacket
//Fields: ContainerId(int), RecipeDisplay(RecipeDisplay); legacy raw byte[] is still accepted on encode
public sealed record ClientboundPlaceGhostRecipePacket(int ContainerId, object RecipeDisplay) : Packet<ClientGamePacketListener>
{
    public static StreamCodec<RegistryFriendlyByteBuf, ClientboundPlaceGhostRecipePacket> StreamCodec { get; } =
        new PlaceGhostRecipeCodec();

    public PacketType<ClientGamePacketListener> Type => GamePacketTypes.ClientboundPlaceGhostRecipe;

    public void Handle(ClientGamePacketListener handler) => handler.HandlePlaceRecipe(this);

    //Typed constructor overload
    public ClientboundPlaceGhostRecipePacket(int containerId,
        NacreCraft.Game.World.Crafting.Display.RecipeDisplay recipeDisplay)
        : this(containerId, (object)recipeDisplay)
    {
    }

    //Typed view of RecipeDisplay
    public NacreCraft.Game.World.Crafting.Display.RecipeDisplay? Display
        => RecipeDisplay as NacreCraft.Game.World.Crafting.Display.RecipeDisplay;

    private sealed class PlaceGhostRecipeCodec : StreamCodec<RegistryFriendlyByteBuf, ClientboundPlaceGhostRecipePacket>
    {
        public ClientboundPlaceGhostRecipePacket Decode(RegistryFriendlyByteBuf buf)
        {
            var containerId = buf.ReadVarInt();
            var display = NacreCraft.Game.World.Crafting.Display.RecipeDisplay.StreamCodec.Decode(buf);
            return new ClientboundPlaceGhostRecipePacket(containerId, (object)display);
        }

        public void Encode(RegistryFriendlyByteBuf buf, ClientboundPlaceGhostRecipePacket value)
        {
            buf.WriteVarInt(value.ContainerId);
            switch (value.RecipeDisplay)
            {
                case NacreCraft.Game.World.Crafting.Display.RecipeDisplay display:
                    NacreCraft.Game.World.Crafting.Display.RecipeDisplay.StreamCodec.Encode(buf, display);
                    return;
                case byte[] legacy:
                    buf.WriteBytes(legacy);
                    return;
                default:
                    throw new InvalidOperationException(
                        $"Unsupported ghost recipe display payload {value.RecipeDisplay?.GetType()}");
            }
        }
    }
}
