using NacreCraft.Game.Server.Network;
using NacreCraft.Network;
using NacreCraft.Network.Protocol.Configuration;

namespace NacreCraft.Game.Server.Network.Config;

//ServerCodeOfConductConfigurationTask sends the server code of conduct during configuration
//Maps to vanilla net.minecraft.server.network.config.ServerCodeOfConductConfigurationTask
public sealed class ServerCodeOfConductConfigurationTask(Func<string> codeOfConduct) : ConfigurationTask
{
    public static readonly ConfigurationTask.Type TYPE = new("server_code_of_conduct");

    public void Start(Action<IPacket> connection)
        => connection(new ClientboundCodeOfConductPacket(codeOfConduct()));

    public ConfigurationTask.Type TaskType => TYPE;
}
