using NacreCraft.Game.Server.Network;
using NacreCraft.Network;
using NacreCraft.Network.Protocol.Configuration;

namespace NacreCraft.Game.Server.Network.Config;

//JoinWorldTask tells the client configuration is complete and the play phase starts
//Maps to vanilla net.minecraft.server.network.config.JoinWorldTask
public sealed class JoinWorldTask : ConfigurationTask
{
    public static readonly ConfigurationTask.Type TYPE = new("join_world");

    public void Start(Action<IPacket> connection)
        => connection(ClientboundFinishConfigurationPacket.Instance);

    public ConfigurationTask.Type TaskType => TYPE;
}
