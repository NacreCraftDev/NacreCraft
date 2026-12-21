# Protocol

NacreCraft targets the **Minecraft 26.2** protocol and uses the vanilla wire format, so clients need no extra patches.

## Frame format

Every packet has three parts:

```text
VarInt length | VarInt packet id | payload
```

A reader must check that the length fits inside the buffer before parsing the id and payload. Empty payloads or invalid lengths are logged; an invalid length closes that connection, it does not take the process down.

## Connection phases

```text
handshake → status / login → configuration → play
```

- **handshake**: protocol version and target phase
- **status**: server list information
- **login**: authentication and entry to configuration
- **configuration**: registries, tags and resource pack information
- **play**: regular game packets

## Configuration phase

The server synchronizes **29 registries**: biome plus the 28 registries in vanilla's `SYNCHRONIZED_REGISTRIES`. Biomes are sent with full contents; the other 28 first send an id list plus an empty marker, and the client loads the contents from its local resources through known packs. Registry ids are ordered lexicographically to match the vanilla resource load order.

Order matters:

1. Wait for the client's known packs response
2. Send registry data
3. Send `update_tags`
4. Send `finish_configuration`

The client requests the known pack `minecraft:core:26.2`, and the version must match the server exactly. Otherwise the client falls back to receiving the full resource set over the network.

Network NBT uses the root-name-less format: a type byte followed by the payload, with no root name. Biome synchronization and component serialization both follow it.

## Packet registration

- The general framework lives in `NacreCraft.Network`
- Business packets live in `Game/Network/Protocol`
- The client and server register through `CreateClientbound` and `CreateServerbound`

The registry must cover every packet the peer may send. A packet whose id has no registered codec fails to decode; the connection logs the id, length and leading bytes, drops that packet and keeps reading.

## Covered serverbound packets

Including but not limited to:

- `client_information`
- `chat_command`, `chat_command_signed`, `chat_ack`, `chat_session_update`
- `player_input`, `player_command`, `set_carried_item`
- `pick_item_from_block`, `pick_item_from_entity`
- `player_abilities`, `swing`, `use_item`, `use_item_on`
- `custom_click_action`, `cookie_response`, `resource_pack`

## Covered clientbound packets

Including but not limited to:

- `login`, `player_info`, `system_chat`, `disguised_chat`
- `add_entity`, `remove_entities`, `move_entity`, `teleport_entity`
- `block_update`, `section_blocks_update`, `block_entity_data`
- `chunk_batch_start`, `chunk_batch_finished`, `level_chunk_with_light`
- `set_health`, `set_time`, `game_event`, `respawn`
- `commands`, `command_suggestions`, `update_tags`

Field counts and types must match 26.2 exactly; one extra or missing field desynchronizes the decoder.
