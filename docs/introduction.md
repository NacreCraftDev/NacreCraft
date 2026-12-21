# What is NacreCraft?

NacreCraft (NC) is a high-performance third-party Minecraft client and server, reimplemented from scratch in C#. The dedicated server and the client are built on the same kernel and share the protocol implementation, registries, world model and gameplay layer. It targets .NET 10 and runs on Windows, Linux and macOS.

It is an independent implementation: NacreCraft contains no Mojang code and ships no Minecraft assets. It is not affiliated with or endorsed by Mojang or Microsoft. To use the client you need your own copy of Minecraft for its jar and asset files; see [Installation](./install.md).

## What it is not

- Not a wrapper, launcher or patcher around the vanilla Java game.
- Not a fork of the vanilla sources. The Java reference is studied for behaviour, and everything is reimplemented in idiomatic C# rather than translated line by line.
- Not feature-complete. This documentation describes what has landed.

## What works today

- **Server** — registries, MCA region storage, the chunk pipeline, the vanilla wire protocol (handshake, status, login, configuration and play), the Brigadier command tree, world generation and a dedicated server loop.
- **Client** — a Vulkan renderer built on the same submission/render split as the vanilla engine, singleplayer and multiplayer screens, resource loading from the vanilla jar and asset index.
- **Mods** — runtime loading from a `mods` folder, dependency resolution, call-site/member/annotation injection rules, and the ModAPI surface.
- **Native layer** — a profiler-hosted native component that reports crashes managed code cannot survive.
- **Data formats** — NBT, DFU upgrades, registry ids and chunk files use the same bytes the original does, so worlds and data packs keep their meaning.

## Compatibility

- Target version: Minecraft 26.2 (protocol 776).
- The same NBT layout, registry ids, region file format, chunk format, packet layouts and DFU upgrade paths.
- The client and server are two sides of one codebase, so a change in the shared layer applies to both.
- See [Protocol](./protocol.md) for the implemented packet surface and [Architecture](./architecture.md) for the layer boundaries.

## Requirements

- Windows 10/11, Linux or macOS.
- The .NET 10 runtime for prebuilt archives on Linux and macOS; the Windows x64 archives carry their runtime and custom CLR. The .NET 10 SDK to build from source.
- A Minecraft 26.2 client jar and its asset index for the client's resources. They are not redistributed with NacreCraft.

## License and links

NacreCraft is licensed under the Apache License 2.0; see the `LICENSE` file in the repository.

- Repository: <https://github.com/NacreCraftDev/NacreCraft>
- Mod API: <https://github.com/NacreCraftDev/NacreCraft.ModApi>
- Mod SDK (`pit`): <https://github.com/NacreCraftDev/NacreCraft.ModSDK>
- Website: <https://nacrecraft.dpdns.org>

Next: [Installation](./install.md) or [Using NacreCraft](./usage.md).
