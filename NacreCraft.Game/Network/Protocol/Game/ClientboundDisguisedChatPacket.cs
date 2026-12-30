namespace NacreCraft.Game.Network.Protocol.Game;

//ClientboundDisguisedChatPacket disguised chat packet, maps to vanilla ClientboundDisguisedChatPacket
//Fields: Message(Component), ChatType(ChatType.Bound)
public sealed record ClientboundDisguisedChatPacket(Component Message, ChatTypeBoundData ChatType) : Packet<ClientGamePacketListener>
{
    public static StreamCodec<FriendlyByteBuf, ClientboundDisguisedChatPacket> StreamCodec { get; } = new DisguisedChatCodec();

    public PacketType<ClientGamePacketListener> Type => GamePacketTypes.ClientboundDisguisedChat;

    public void Handle(ClientGamePacketListener handler) => handler.HandleDisguisedChat(this);

    private sealed class DisguisedChatCodec : StreamCodec<FriendlyByteBuf, ClientboundDisguisedChatPacket>
    {
        //Vanilla order: message component, chat type bound, which carries holder id or inline type plus sender and target names
        public ClientboundDisguisedChatPacket Decode(FriendlyByteBuf buf)
        {
            var message = ComponentSerialization.StreamCodec.Decode(buf);
            var chatType = ChatTypeBoundData.Read(buf);
            return new ClientboundDisguisedChatPacket(message, chatType);
        }

        public void Encode(FriendlyByteBuf buf, ClientboundDisguisedChatPacket value)
        {
            ComponentSerialization.StreamCodec.Encode(buf, value.Message);
            value.ChatType.Write(buf);
        }
    }
}
