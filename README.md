# NacreCraft

An open-source Minecraft implementation written in C#. Almost everything is essentially ported over, with a small amount of decompilation involved, though the bulk of the code is written in idiomatic C#.

(It's worth mentioning that this project used LLMs — otherwise it would have been difficult to complete.)

## Layout

Layers are dependency tiers — layer 0 depends on nothing, layer 4 sits on top of everything. Each module carries its own `README.md` describing what it is responsible for.

| Layer | Module | Role |
|---|---|---|
| 0 | `NacreCraft.Primitives` | `ChunkPos`, `BlockPos`, `SectionPos`, `Vec3i`, `Direction`, voxel shapes |
| 0 | `NacreCraft.Config` | `SharedConstants`, `Fixes`, `Optimizations`, `DebugFlags` |
| 1 | `NacreCraft.Util` | Logging, `CrashReport`, `BitSet`, `Mth`, executors, `Xoroshiro128++`, `Profiler` |
| 1 | `NacreCraft.Nbt` | 13 tags, `NbtOps`, SNBT parser |
| 1 | `NacreCraft.Codec` | `Codec` / `MapCodec` / `DynamicOps`, `RecordCodecBuilder` |
| 1 | `NacreCraft.DataFixer` | DFU stages, higher-kinded simulation, Profunctor optics |
| 2 | `NacreCraft.Storage` | MCA, `PalettedContainer`, `IOWorker`, `ChunkSource`, scheduled ticks |
| 2 | `NacreCraft.Registry` | `Identifier`, `ResourceKey<T>`, `Holder<T>` |
| 3 | `NacreCraft.Network` | Connection state machines, codecs |
| 3 | `NacreCraft.Commands` | Brigadier port |
| 3 | `NacreCraft.Network.Chat` | Text components |
| 4 | `NacreCraft.Resources` | Resource pack framework |
| 4 | `NacreCraft.Gpu` | Vulkan, submission/render phase separation |
| — | `NacreCraft` | Kernel entry, embeds the sub-DLLs as resources |
| — | `NacreCraft.Game` | Shared client/server gameplay code |
| — | `NacreCraft.Client` | Client runtime and client-side protocol listeners |
| — | `NacreCraft.Server` | Dedicated server runtime |
| — | `NacreCraft.ModLoader` | Runtime mod loading and injection |
| — | `NacreCraft.Loader` | CLI launcher, jar asset extraction |
| — | `NacreCraft.TPGA` | Auth/proxy service, independent of the kernel |
| — | `NacreCraft.SourceGenerator` | Roslyn source generators for the kernel |

## Documentation

- [docs.nacrecraft.dpdns.org](https://docs.nacrecraft.dpdns.org/)

## License

Apache-2.0. See [LICENSE](./LICENSE).