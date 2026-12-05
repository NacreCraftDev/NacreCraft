# NacreCraft

**NacreCraft main site: <https://docs.nacrecraft.dpdns.org/>**

An open-source, cross-platform Minecraft client and server rewritten from scratch in C# targeting .NET 10. It matches vanilla Minecraft 26.2 (protocol 776) exactly, sharing a single kernel between client and server.

This is an independent implementation, not a derivative of Minecraft. No code or assets are taken from Mojang. You must provide your own client jar and assets.

## Capabilities

- **Data Formats** — Full NBT support (all 13 tag types, SNBT, `NbtOps`) and a pure C# Data Fixer Upper (DFU) with higher-kinded simulation and Profunctor optics.
- **World & Storage** — MCA region files, `PalettedContainer` strategies, and a priority-based async `IOWorker` for chunk and tick data.
- **Networking** — Complete protocol implementation (handshake, login, configuration, play) with Varint/Varlong codecs and compression.
- **Rendering** — A Vulkan renderer (via Silk.NET) featuring a submission/render phase split, dynamic pipelines, and decoupled 20 tps ticking.
- **Modding** — A runtime `ModLoader` with dependency resolution, injection rules, and an embedded-assembly kernel.

## Documentation

Full documentation is available at the [NacreCraft Docs](https://docs.nacrecraft.dpdns.org/).

## Repositories

- **NacreCraft** (this repo) — Kernel, game layer, GPU, client/server, and loader.
- [NacreCraft.ModApi](https://github.com/NacreCraftDev/NacreCraft.ModApi) — The mod API surface.
- [NacreCraft.DevTools](https://github.com/NacreCraftDev/NacreCraft.DevTools) — The `pit` CLI and project templates.

## License

Apache-2.0. See [LICENSE](./LICENSE).
