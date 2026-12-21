# What is NacreCraft?

NacreCraft (NC) is an open-source implementation of Minecraft written in C# — an open-source alternative to the vanilla Java edition, with both the dedicated server and the client built on the same kernel. It aims to reproduce Minecraft 26.2's behaviour, data formats and network protocol. Most subsystems follow the vanilla design closely, with a small amount of decompilation used as a reference; the bulk of the code is written in idiomatic C#. It targets .NET 10 and runs on Windows, Linux and macOS.

NacreCraft is an independent implementation, not an official Minecraft product, and is not affiliated with or endorsed by Mojang or Microsoft. It contains no Mojang code and ships no Minecraft assets. To use the client you need your own copy of Minecraft for its jar and asset files; see [Installation](./install.md).

## What it is not

- Not a wrapper, launcher or patcher around the vanilla Java game.
- Not a fork of the vanilla Java sources. The Java implementation is studied as a behavioural reference, and the code is written in idiomatic C# rather than translated line by line.
- Not feature-complete. NacreCraft is under active development; this documentation describes what has landed.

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
- See [Protocol](../Architecture/protocol.md) for the implemented packet surface and [Architecture](../Architecture/architecture.md) for the layer boundaries.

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
