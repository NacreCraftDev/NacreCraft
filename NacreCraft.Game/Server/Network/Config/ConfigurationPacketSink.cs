using NacreCraft.Network;
using NacreCraft.Network.Protocol.Common;
using NacreCraft.Network.Protocol.Configuration;

namespace NacreCraft.Game.Server.Network.Config;

//ConfigurationPacketSink adapts a Connection to the IPacket callback used by ConfigurationTask
//Maps to the Consumer<Packet<?>> sink of vanilla configuration tasks while keeping NC's non-generic packet callback
public static class ConfigurationPacketSink
{
    public static void Send(Connection connection, IPacket packet)
    {
        switch (packet)
        {
            case ClientboundFinishConfigurationPacket finish:
                connection.Send(finish);
                break;
            case ClientboundCodeOfConductPacket codeOfConduct:
                connection.Send(codeOfConduct);
                break;
            case ClientboundResourcePackPushPacket resourcePack:
                connection.Send(resourcePack);
                break;
            case ClientboundSelectKnownPacks selectKnownPacks:
                connection.Send(selectKnownPacks);
                break;
            case ClientboundRegistryDataPacket registryData:
                connection.Send(registryData);
                break;
            case ClientboundUpdateTagsPacket updateTags:
                connection.Send(updateTags);
                break;
            default:
                throw new InvalidOperationException($"Unsupported configuration task packet {packet.GetType().Name}");
        }
    }
}
