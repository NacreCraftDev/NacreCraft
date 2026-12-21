# Packet reference

NacreCraft speaks the Minecraft 26.2 wire protocol. This page describes how packets are identified, registered and dispatched, and how to find the packet you need. It is not a field-by-field protocol dump; the authoritative layouts are the `StreamCodec` implementations next to each packet class.

The connection phases are in [Protocol](./protocol.md).

## Identity

Every packet type has:

- a **network id**, assigned in the vanilla registration order for the current protocol;
- a **protocol** (`Handshake`, `Status`, `Login`, `Configuration`, `Play`);
- a **direction** (`Serverbound` or `Clientbound`);
- a **stream codec** that reads and writes the payload.

The id is part of the wire format. Adding a packet in the middle of a table shifts every later id and breaks the peer, so new entries are appended in the same order vanilla uses.

## Registration

`NacreCraft.Network` holds the framework and the non-play phase tables:

| Table | Location |
| --- | --- |
| Handshake | `Network/Protocol/Handshake/HandshakeProtocols.cs` |
| Status | `Network/Protocol/Status/StatusProtocols.cs` |
| Login | `Network/Protocol/Login/LoginProtocols.cs` |
| Configuration | `Network/Protocol/Configuration/ConfigurationProtocols.cs` |
| Play | `Game/Network/Protocol/Game/GameProtocols.cs` |

`ProtocolInfoBuilder<THandler>` accumulates entries:

```csharp
new ProtocolInfoBuilder<ServerGamePacketListener>(ConnectionProtocol.Play, FlowDirection.Serverbound)
    .AddPacket(GamePacketTypes.ServerboundAttack, ServerboundAttackPacket.StreamCodec)
    .AddPacketCommon(CommonPacketTypes.ServerboundClientInformation, ServerboundClientInformationPacket.StreamCodec)
    .BuildUnbound();
```

- `AddPacket` registers a packet whose handler type is the table's handler.
- `AddPacketCommon` bridges a packet declared against a parent listener (the common configuration/play listener) into a child protocol.
- `WithBundlePacket` registers a bundle packet, its delimiter and the bundling info.
- `Extend` reopens a built table so a side can add its own packets without duplicating the shared list. The client uses this for serverbound packets only its screens send.

The game tables are split by direction:

- `GameProtocols.Serverbound` — what a client sends during play.
- `GameProtocols.Clientbound` — what a server sends during play.
- `ClientGameProtocols.Serverbound` — the client's extension of the shared serverbound table.

`PacketType` carries the id, protocol and direction. `ProtocolInfo.Details.ListPackets` walks a table and reports each type with its network id, which is how tests assert id alignment.

## Dispatch

A connection holds the current inbound and outbound protocol. The read thread:

1. Reads a VarInt frame length.
2. Reads the payload.
3. Decodes it with the current inbound protocol's codec.
4. If the phase is handshake, status or login, handles it on the read thread.
5. If the phase is configuration or play, queues the packet for the main thread.

The main thread drains the queue in `Connection.Tick` and calls the listener's `Handle` method through `PacketProcessor`. This is why play-phase packet handling is single-threaded and why a slow handler stalls the tick.

A packet whose id has no codec fails to decode. The connection logs the id, length, remote address, protocol and the first payload bytes, drops that packet and keeps reading. A malformed frame — a VarInt length that is zero, over 2 MiB or truncated — throws in `ReceiveRaw`; the read loop catches the IO error and disconnects the connection.

## Compression and encryption

`Connection` applies both in the same order as vanilla:

- **Compression.** `CompressionThreshold` is set through `setup_compression`. A payload longer than the threshold is compressed; `-1` disables compression. The threshold is `network-compression-threshold` on the server.
- **Encryption.** `EnableEncryption` installs the AES key after login. Once enabled, every read and write goes through `CryptoHelper`.

Sends are queued: `Send` only enqueues, and a background write thread performs encode → compress → encrypt → stream write. This keeps the main thread out of the socket path.

## Bundling and chunk batches

`WithBundlePacket` registers a bundle packet type, a delimiter packet and a bundling rule. The bundle collects packets until the delimiter, then delivers them as one unit. Chunk sending uses the chunk batch packets (`chunk_batch_start`, `chunk_batch_finished`) so the client can acknowledge a batch instead of every chunk.

## Custom payload

Mods do not add new packet ids. They register a `NcChannel` and exchange `custom_payload` / `clientbound_custom_payload` payloads:

- `NcNetworking.Register(id)` creates the channel.
- `NcChannel.SendToPlayer`, `SendToAll` and `SendToServer` send bytes.
- `NcChannel.Received` delivers incoming payloads.

The channel id is namespaced. A peer without the mod has no handler for that channel, so only send channel payloads to clients that also have the mod. See [Capabilities and limits](../Modding/mod-capabilities.md#networking).

## Finding a packet

1. Start from the phase: handshake, status, login, configuration or play.
2. Search the matching table for the packet name or id.
3. Open the packet class; the `StreamCodec` immediately below the class is the field layout.
4. Check the listener interface for the `Handle` method that consumes it.

Most gameplay packets live under `NacreCraft.Game/Network/Protocol/Game`. Handshake, status, login and configuration handlers live under the side that owns them (`NacreCraft.Server/Network/Protocol`, `NacreCraft.Client/Network/Protocol`), while the shared codecs are in `NacreCraft.Network/Protocol`.

## Adding a packet

1. Define the packet class and its `StreamCodec`; match the vanilla field order and types exactly.
2. Add the `PacketType` with the correct network id, protocol and direction.
3. Register it in the matching `ProtocolInfoBuilder` table. Append; do not insert.
4. Add the `Handle` method to the listener interface and implementation.
5. If the packet exists in both directions or both sides, check `AddPacketCommon` and the client `Extend` table.
6. Run the packet id alignment tests; a shifted id is the usual failure.
7. If the packet is a new gameplay packet with a vanilla id, the peer must already know it. A mod-only packet belongs in a custom payload channel instead.

## Diagnostics

| Switch | Output |
| --- | --- |
| `NACRECRAFT_PACKET_LOG=1` | One line per sent and received packet, with class name, id and byte count. Expensive. |
| Decode warning | `Failed to decode packet ... id=... length=... head=...`; the leading bytes identify non-protocol traffic. |
| `--debug` | Protocol transitions and connection cleanup details. |

## Limits

- Packet ids and layouts are fixed to 26.2. A different game version is not supported by the same build.
- A decode failure drops one packet, not the connection; a desynchronized stream usually shows up as a run of decode warnings or a disconnect from the peer.
- Play-phase handlers run on the main thread; long work belongs in a queue, not in `Handle`.
- There is no Netty pipeline; reads are blocking threads and writes are queued to a write path.
- Custom payload channels are the only mod packet extension point.

See [Protocol](./protocol.md) for the phase order and the configuration-phase registry sync.
