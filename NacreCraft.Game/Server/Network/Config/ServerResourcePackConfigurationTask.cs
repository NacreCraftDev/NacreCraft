using NacreCraft.Game.Server.Network;
using NacreCraft.Network;
using NacreCraft.Network.Protocol.Common;

namespace NacreCraft.Game.Server.Network.Config;

//ServerResourcePackConfigurationTask pushes the configured server resource pack during configuration
//Maps to vanilla net.minecraft.server.network.config.ServerResourcePackConfigurationTask
//NC's push packet keeps the prompt as a plain string and has no forced flag here, so forced is false
public sealed class ServerResourcePackConfigurationTask(MinecraftServer.ServerResourcePackInfo info) : ConfigurationTask
{
    public static readonly ConfigurationTask.Type TYPE = new("server_resource_pack");

    public void Start(Action<IPacket> connection)
        => connection(new ClientboundResourcePackPushPacket(
            info.Id, info.Url, info.Hash, info.IsRequired, false, info.Prompt ?? string.Empty));

    public ConfigurationTask.Type TaskType => TYPE;
}
