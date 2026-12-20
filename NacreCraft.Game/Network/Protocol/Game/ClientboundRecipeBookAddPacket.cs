using NacreCraft.Game.World.Crafting.Display;
using NacreCraft.Logging;
using NacreCraft.Network;

namespace NacreCraft.Game.Network.Protocol.Game;

//ClientboundRecipeBookAddPacket recipe book add packet, maps to vanilla ClientboundRecipeBookAddPacket
//Entries carries the typed recipe display entries; the legacy raw byte[] payload is still accepted on encode for source compatibility
public sealed record ClientboundRecipeBookAddPacket(object Entries, bool Replace) : Packet<ClientGamePacketListener>
{
    public static StreamCodec<RegistryFriendlyByteBuf, ClientboundRecipeBookAddPacket> StreamCodec { get; } =
        new RecipeBookAddCodec();

    public PacketType<ClientGamePacketListener> Type => GamePacketTypes.ClientboundRecipeBookAdd;

    public void Handle(ClientGamePacketListener handler) => handler.HandleRecipeBookAdd(this);

    //Typed constructor overload
    public ClientboundRecipeBookAddPacket(IReadOnlyList<Entry> entries, bool replace) : this((object)entries, replace)
    {
    }

    //EntriesList typed view of Entries, null when a legacy raw payload is held
    public IReadOnlyList<Entry>? EntriesList => Entries as IReadOnlyList<Entry>;

    //Entry one recipe book add entry, maps to vanilla ClientboundRecipeBookAddPacket.Entry
    public sealed record Entry(RecipeDisplayEntry Contents, byte Flags)
    {
        public const byte FlagNotification = 1;
        public const byte FlagHighlight = 2;

        public Entry(RecipeDisplayEntry contents, bool notification, bool highlight)
            : this(contents, (byte)((notification ? FlagNotification : 0) | (highlight ? FlagHighlight : 0)))
        {
        }

        public bool Notification => (Flags & FlagNotification) != 0;

        public bool Highlight => (Flags & FlagHighlight) != 0;

        public static readonly StreamCodec<RegistryFriendlyByteBuf, Entry> StreamCodec = new EntryCodec();
    }

    private sealed class EntryCodec : StreamCodec<RegistryFriendlyByteBuf, Entry>
    {
        public Entry Decode(RegistryFriendlyByteBuf buf)
            => new(RecipeDisplayEntry.StreamCodec.Decode(buf), buf.ReadByte());

        public void Encode(RegistryFriendlyByteBuf buf, Entry value)
        {
            RecipeDisplayEntry.StreamCodec.Encode(buf, value.Contents);
            buf.WriteByte(value.Flags);
        }
    }

    private sealed class RecipeBookAddCodec : StreamCodec<RegistryFriendlyByteBuf, ClientboundRecipeBookAddPacket>
    {
        public ClientboundRecipeBookAddPacket Decode(RegistryFriendlyByteBuf buf)
        {
            var count = buf.ReadVarInt();
            if (count < 0) throw new InvalidOperationException($"Invalid recipe book entry count {count}");
            var entries = new List<Entry>(Math.Min(count, 65536));
            for (var i = 0; i < count; i++) entries.Add(Entry.StreamCodec.Decode(buf));
            var replace = buf.ReadBoolean();
            return new ClientboundRecipeBookAddPacket((object)entries, replace);
        }

        public void Encode(RegistryFriendlyByteBuf buf, ClientboundRecipeBookAddPacket value)
        {
            //Legacy raw payload: kept verbatim for old callers; new callers should pass typed entries
            if (value.Entries is byte[] payload)
            {
                buf.WriteBytes(payload);
                return;
            }
            IReadOnlyList<Entry> entries = value.Entries switch
            {
                IReadOnlyList<Entry> list => list,
                IEnumerable<Entry> enumerable => enumerable.ToList(),
                _ => throw new InvalidOperationException($"Unsupported recipe book entries payload {value.Entries?.GetType()}"),
            };
            buf.WriteVarInt(entries.Count);
            foreach (var entry in entries) Entry.StreamCodec.Encode(buf, entry);
            buf.WriteBoolean(value.Replace);
        }
    }
}
