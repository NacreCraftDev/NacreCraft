# NacreCraft

An open-source Minecraft implementation written in C#. Almost everything is essentially ported over, with a small amount of decompilation involved, though the bulk of the code is written in idiomatic C#.

(It's worth mentioning that this project used LLMs — otherwise it would have been difficult to complete.)

## Layout

Layers are dependency tiers — layer 0 depends on nothing, and each higher layer builds only on lower layers. Project READMEs describe the responsibilities of individual modules.

| Layer | Module | Role |
|---|---|---|
| 0 | `NacreCraft.Primitives` | `ChunkPos`, `BlockPos`, `SectionPos`, `Vec3i`, `Direction`, voxel shapes |
| 0 | `NacreCraft.Config` | `SharedConstants`, `Fixes`, `OptimizationFlags`, `DebugFlags`, `DebugMode` |
| 0 | `NacreCraft.Logging` | Structured `Log` sinks, batched console/file output, log archiving and retention |
| 0 | `NacreCraft.Hook` | IL rewrite and runtime-patch rule engine used by the mod loader |
| 0 | `NacreCraft.SourceGenerator` | Roslyn analyzer/source generators for codecs and DataFixer types |
| 1 | `NacreCraft.Boot` | `AppPaths`, kernel assembly resolution, early crash guard and native-layer relaunch |
| 1 | `NacreCraft.Codec` | `Codec` / `MapCodec` / `DynamicOps`, `RecordCodecBuilder` |
| 2 | `NacreCraft.Util` | `CrashReport`, `BitSet`, `Mth`, executors, `Xoroshiro128++`, `Profiler` |
| 2 | `NacreCraft.ModLoader` | Runtime mod loading, manifest scanning and injection rule assembly (modding branch; not referenced by kernel modules) |
| 3 | `NacreCraft.Nbt` | 13 tags, `NbtOps`, SNBT parser |
| 4 | `NacreCraft.Registry` | `Identifier`, `ResourceKey<T>`, `Holder<T>`, registries, block-state model |
| 5 | `NacreCraft.Commands` | Brigadier port and command framework |
| 6 | `NacreCraft.DataFixer` | DFU stages, higher-kinded simulation, Profunctor optics |
| 7 | `NacreCraft.Network` | Connection state machines, packet codecs, chat components |
| 7 | `NacreCraft.Storage` | MCA, `PalettedContainer`, `IOWorker`, `ChunkSource`, scheduled ticks, lighting |
| 8 | `NacreCraft.Resources` | Resource-pack framework and data-driven registry loading |
| 9 | `NacreCraft` | Kernel entry and main aggregation library: bootstrap, launch options, language loading and shared settings |
| 10 | `NacreCraft.Game` | Shared client/server gameplay code, world model, world generation and play protocol |
| 11 | `NacreCraft.Client` | Client runtime, Blaze3d renderer, GUI and client-side protocol listeners |
| 11 | `NacreCraft.Server` | Dedicated server runtime, console, RCON and server GUI |
| 12 | `NacreCraft.ClientStart` | Standalone client entry point; optional mod loader bootstrap |
| 12 | `NacreCraft.ServerStart` | Standalone server entry point; optional mod loader bootstrap |
| 12 | `NacreCraft.Loader` | Combined CLI launcher selecting client or server mode |

Supporting components outside the managed dependency chain:

| Module | Role |
|---|---|
| `NacreCraft.Native` | Rust native profiler layer: hardware-fault crash reporting and optional ReJIT injection |

`NacreCraft.Deploy.*`, `NacreCraft.KernelDeploy.targets`, `NacreCraft.Native.targets`, `NacreCraft.RuntimeOverlay.targets`, `NacreCraft.ReadyToRun.targets` and `NacreCraft.StripKernelDeps.ps1` handle kernel assembly layout, native assets, runtime overlay and publish packaging.

## Documentation

- [docs.nacrecraft.dpdns.org](https://docs.nacrecraft.dpdns.org/)

## License

Apache-2.0. See [LICENSE](./LICENSE).