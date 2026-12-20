using NacreCraft.Game.World.Crafting;
using NacreCraft.Network;

namespace NacreCraft.Game.Network.Protocol.Game;

//ClientboundRecipeBookSettingsPacket recipe book settings packet, maps to vanilla ClientboundRecipeBookSettingsPacket
//BookSettings accepts RecipeBookSettingsData or the live RecipeBookSettings state object
public sealed record ClientboundRecipeBookSettingsPacket(object BookSettings) : Packet<ClientGamePacketListener>
{
    public static StreamCodec<FriendlyByteBuf, ClientboundRecipeBookSettingsPacket> StreamCodec { get; } =
        new RecipeBookSettingsCodec();

    public PacketType<ClientGamePacketListener> Type => GamePacketTypes.ClientboundRecipeBookSettings;

    public void Handle(ClientGamePacketListener handler) => handler.HandleRecipeBookSettings(this);

    //Typed data constructor
    public ClientboundRecipeBookSettingsPacket(RecipeBookSettingsData settings) : this((object)settings)
    {
    }

    //Live settings object constructor
    public ClientboundRecipeBookSettingsPacket(RecipeBookSettings settings) : this((object)settings)
    {
    }

    //SettingsData typed view of BookSettings
    public RecipeBookSettingsData SettingsData => BookSettings switch
    {
        RecipeBookSettingsData data => data,
        RecipeBookSettings settings => settings.ToData(),
        _ => throw new InvalidOperationException($"Unsupported recipe book settings payload {BookSettings?.GetType()}"),
    };

    private sealed class RecipeBookSettingsCodec : StreamCodec<FriendlyByteBuf, ClientboundRecipeBookSettingsPacket>
    {
        //Vanilla writes one open/filtering pair per book type in crafting, furnace, blast furnace, smoker order
        public ClientboundRecipeBookSettingsPacket Decode(FriendlyByteBuf buf)
            => new(new RecipeBookSettingsData(
                buf.ReadBoolean(),
                buf.ReadBoolean(),
                buf.ReadBoolean(),
                buf.ReadBoolean(),
                buf.ReadBoolean(),
                buf.ReadBoolean(),
                buf.ReadBoolean(),
                buf.ReadBoolean()));

        public void Encode(FriendlyByteBuf buf, ClientboundRecipeBookSettingsPacket value)
        {
            var settings = value.SettingsData;
            buf.WriteBoolean(settings.CraftingOpen);
            buf.WriteBoolean(settings.CraftingFiltering);
            buf.WriteBoolean(settings.FurnaceOpen);
            buf.WriteBoolean(settings.FurnaceFiltering);
            buf.WriteBoolean(settings.BlastFurnaceOpen);
            buf.WriteBoolean(settings.BlastFurnaceFiltering);
            buf.WriteBoolean(settings.SmokerOpen);
            buf.WriteBoolean(settings.SmokerFiltering);
        }
    }
}

//RecipeBookSettingsData open/filtering flags for each recipe book type
public sealed record RecipeBookSettingsData(
    bool CraftingOpen,
    bool CraftingFiltering,
    bool FurnaceOpen,
    bool FurnaceFiltering,
    bool BlastFurnaceOpen,
    bool BlastFurnaceFiltering,
    bool SmokerOpen,
    bool SmokerFiltering)
{
    public static readonly RecipeBookSettingsData Default = new(false, false, false, false, false, false, false, false);
}
