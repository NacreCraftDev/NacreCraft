using NacreCraft.Game.Server.Network;
using NacreCraft.Network;
using NacreCraft.Network.Protocol.Configuration;
using KnownPack = NacreCraft.Network.Protocol.Configuration.KnownPack;

namespace NacreCraft.Game.Server.Network.Config;

//SynchronizeRegistriesTask negotiates known packs and sends registry data after the client answers
//Maps to vanilla net.minecraft.server.network.config.SynchronizeRegistriesTask
//NC always sends the synchronized registry/tag payload through the installed callback; the accepted pack
//set is kept for protocol parity and diagnostics, since NC currently has one built-in core pack
public sealed class SynchronizeRegistriesTask : ConfigurationTask
{
    public static readonly ConfigurationTask.Type TYPE = new("synchronize_registries");

    private readonly List<KnownPack> _requestedPacks;
    private readonly Action<Action<IPacket>> _sendRegistries;
    private IReadOnlyList<KnownPack>? _acceptedPacks;

    public SynchronizeRegistriesTask(List<KnownPack> requestedPacks, Action<Action<IPacket>> sendRegistries)
    {
        _requestedPacks = requestedPacks;
        _sendRegistries = sendRegistries;
    }

    public IReadOnlyList<KnownPack> RequestedPacks => _requestedPacks;

    public IReadOnlyList<KnownPack>? AcceptedPacks => _acceptedPacks;

    public void Start(Action<IPacket> connection)
        => connection(new ClientboundSelectKnownPacks(_requestedPacks));

    public void HandleResponse(IReadOnlyList<KnownPack> acceptedPacks, Action<IPacket> connection)
    {
        _acceptedPacks = acceptedPacks;
        _sendRegistries(connection);
    }

    public ConfigurationTask.Type TaskType => TYPE;
}
