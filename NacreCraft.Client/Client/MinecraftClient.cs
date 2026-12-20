using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using NacreCraft.Client.Level;
using NacreCraft.Client.Player;
using NacreCraft.Client.Language;
using NacreCraft.Client.Telemetry;
using NacreCraft.Game.World.Level;
using NacreCraft.Client.Render;
using NacreCraft.Client.Render.Particle;
using NacreCraft.Client.Render.Atlas;
using NacreCraft.Client.Render.Entity;
using NacreCraft.Client.Render.Model;
using NacreCraft.Client.Render.Block;
using NacreCraft.Client.Render.World;
using NacreCraft.Client.Sounds;
using NacreCraft.Client.Input;
using NacreCraft.Client.Network.Protocol.Game;
using NacreCraft.Client.Gui;
using NacreCraft.Client.Gui.Screens;
using NacreCraft.Game;
using NacreCraft.Game.Network;
using NacreCraft.Game.World.Entity;
using NacreCraft.Client.Blaze3d.Systems;
using NacreCraft.Client.Blaze3d.Buffers;
using NacreCraft.Client.Blaze3d.Textures;
using NacreCraft.Client.Blaze3d.Shaders;
using NacreCraft.Client.Blaze3d.Pipeline;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Blaze3d.Vulkan;
using NacreCraft.Client.Blaze3d.Platform;
using NacreCraft.Client.Blaze3d.Font;
using NacreCraft.Logging;
using NacreCraft.Network;
using NacreCraft.Resources;
using NacreCraft.Client.Blaze3d.Resource;
using NacreCraft.Client.Blaze3d.Audio;
using NacreCraft.Client.Blaze3d.Framegraph;
using NacreCraft.Client.Blaze3d.Preprocessor;
using NacreCraft.Client.Blaze3d.Util;
using NacreCraft.Client.Render.Texture;
using NacreCraft.Client.Render.Texture.Atlas;
using NacreCraft.Client.Render.Item;
using NacreCraft.Client.Render.Entity.State;
using NacreCraft.Client.Render.State.Gui;
using NacreCraft.Client.Gui.Render;
using NacreCraft.Client.Gui.Render.State;
using NacreCraft.Client.Gui.Render.Pip;
using NacreCraft.Client.Gui.Navigation;
using NacreCraft.Client.Gui.Layouts;
using NacreCraft.Client.Gui.Font;
using NacreCraft.Client.Gui.Font.Providers;
using NacreCraft.Client.Gui.Font.Glyphs;
using NacreCraft.Client.Model;
using NacreCraft.Client.Model.Geom;
using NacreCraft.Client.Resources.Metadata.Gui;
using NacreCraft.Util;
using NacreCraft.Util.Tracing;

namespace NacreCraft.Client;

//MinecraftClient client main loop, maps to vanilla net.minecraft.client.Minecraft
//Holds GameConfig and runtime state, providing the Run and Stop main loop skeleton
//Phase 11.35 added the empty loop shell, 11.46 added frame rate control, 11.49 added dual modes + the Tick quartet
//Dual mode: with gpuApp it runs window-driven with Tick on FrameUpdate; without gpuApp it runs while+sleep for tests
//S3 holds the ClientLevel/LevelRenderer world render chain; ConnectServer establishes a network connection, receives chunks, and displays terrain
public sealed class MinecraftClient : IDisposable
{
    //TargetFps target frames per second, aligned to 60 FPS
    public const int TargetFps = 60;
    //TargetFrameMillis target per-frame duration, about 16.67ms
    public const int TargetFrameMillis = 1000 / TargetFps;

    private volatile bool _running;
    private long _frameCount;
    //Frame timing for the telemetry samplers: last frame timestamp, rolling one-second FPS window, last frame duration
    private long _lastFrameTimestamp;
    private long _fpsWindowStartTimestamp;
    private int _fpsWindowFrames;
    private int _currentFps;
    private long _lastFrameTimeNs;
    //Telemetry manager compiled in both modes; TelemetryBuild.Enabled hardcodes the sender off by default
    private readonly ClientTelemetryManager _telemetryManager;
    private WorldSessionTelemetryManager? _worldTelemetry;
    //_lastPlayerTickCount last world tick the local player physics ran on, so physics follows the 20 Hz world tick rather than the frame rate
    private long _lastPlayerTickCount;
    private readonly CancellationTokenSource _shutdownCts = new();
    //_sounds sound registry and OpenAL playback; null when OpenAL is unavailable
    private SoundManager? _sounds;
    //_mouseCaptured mirror of the cursor mode the game asked the window for, updated on the tick thread
    private bool _mouseCaptured;
    //_windowFocused false while another application owns the keyboard; mouse look and held keys are released then
    private bool _windowFocused = true;
    //Look deltas accumulate on the render thread and are consumed by the tick thread, like vanilla MouseHandler
    private readonly object _lookLock = new();
    private float _pendingLookYaw;
    private float _pendingLookPitch;
    //Sound packets arrive on the network thread; the tick thread resolves entity positions and the render thread stops
    private readonly ConcurrentQueue<ClientPacketState.SoundEventRecord> _pendingSoundPackets = new();
    private readonly ConcurrentQueue<(NacreCraft.Registry.Identifier? Name, NacreCraft.Registry.SoundSource? Source)> _pendingSoundStops = new();
    //Particle/explosion/entity-effect packets arrive on the network thread and are drained on the tick thread
    private readonly ConcurrentQueue<ClientPacketState.ParticleEventRecord> _pendingParticles = new();
    private readonly ConcurrentQueue<ClientPacketState.ExplosionEventRecord> _pendingExplosions = new();
    private readonly ConcurrentQueue<(int EntityId, byte EventId)> _pendingEntityEffects = new();
    private readonly ParticleEngine _particles = new();
    //_input held-key state feeding LocalPlayer movement
    private readonly InputState _input = new();
    //SleepBudgetMillis per-frame sleep budget; tests set 0 to speed up, production uses the 16ms default
    private int _sleepBudgetMillis = TargetFrameMillis;
    //GpuApp nullable; null runs Headless mode for server integration and GPU-less tests
    private readonly VulkanGuiApp? _gpuApp;
    //Connection nullable; null skips network packet processing for singleplayer or test scenarios
    private Connection? _connection;
    //ScreenManager nullable; null skips screen logic for Headless tests
    private readonly ScreenManager? _screens;
    //ServerResources nullable; null skips data-driven queries such as Tags for Headless tests
    private readonly ReloadableServerResources? _rsr;
    //_pendingTasks work queued from other threads, drained on the tick thread; maps to vanilla BlockableEventLoop.pendingRunnables
    private readonly ConcurrentQueue<System.Action> _pendingTasks = new();
    //_guiTasks work queued for the render thread; the control tree belongs to the render thread, so anything that
    //switches screens from game logic goes through here instead of touching the GUI off-thread
    private readonly ConcurrentQueue<System.Action> _guiTasks = new();
    //ResourceManager resource manager for block model loading and texture collection
    private readonly ResourceManager? _resourceManager;
    //PackRepository the repository the resource manager was built from; a reload re-discovers it and rebuilds the manager
    private readonly PackRepository? _packRepository;
    //Language client language table; nullable, null means no language switching, for Headless tests
    private readonly ClientLanguage? _language;
    //ClientLevel client world holding network chunks, filled by the listener after ConnectServer
    private readonly ClientLevel _level = new();
    //Camera world render camera, updated each Tick from the local player state
    private readonly Camera _camera = new();
    //World render chain created once the swapchain is ready on the first frame and injected into gpuApp
    private SectionRenderDispatcher? _worldDispatcher;
    private LevelRenderer? _worldRenderer;
    private bool _worldRendererInitialized;
    //Lightmap light texture refreshed each Tick from Level.SkyBrightness; internal dirtiness check avoids re-upload
    private LightTexture? _lightTexture;
    //DebugGizmos collector drained by the world pass every frame; mods and diagnostics add gizmos through it
    public NacreCraft.Game.Gizmos.SimpleGizmoCollector DebugGizmos { get; } = new();

    //GameConfig client config, the options.txt load result
    public GameConfig Config { get; }

    //Packs the resource pack repository, exposed to the resource-pack selection screen
    public PackRepository? Packs => _packRepository;

    //CurrentScreen the active screen, used by input state to pause movement under menus
    public Screen? CurrentScreen => _screens?.Current;

    //Player local player entity, owns the client movement physics and the position packets; HUD and game logic read Health/Food/Pos etc.
    public LocalPlayer Player { get; }

    //Current the client that is running right now, which is how a mod reaches the local player and the screens
    //The startup creates a single instance and Dispose clears it, so a mod never holds a disposed client
    public static MinecraftClient? Current { get; private set; }

    //GpuApp held Vulkan GUI app, non-null in window-driven mode
    public VulkanGuiApp? GpuApp => _gpuApp;

    //Connection held network connection; when non-null, Tick calls its Tick to process inbound packets
    public Connection? Connection => _connection;

    //Screens screen manager; when non-null it drives the screen lifecycle
    public ScreenManager? Screens => _screens;

    //ServerResources server reloadable resource set; when non-null it serves client data-driven queries such as Tags
    public ReloadableServerResources? ServerResources => _rsr;

    //Resources resource manager; when non-null, the language screen calls Reload after switching language to rerun the reload chain
    public ResourceManager? Resources => _resourceManager;

    //Language client language table; when non-null, the language screen reads/writes the current code and available list
    public ClientLanguage? Language => _language;

    //Level client world chunk data source, for diagnostics
    public ClientLevel Level => _level;

    //Sounds client sound manager, null when audio initialization failed; exposed for screens and gameplay code
    public SoundManager? Sounds => _sounds;

    //SetScreen switches screens, delegated to ScreenManager; null means close the current screen
    public void SetScreen(Screen? screen) => _screens?.SetScreen(screen);

    //PushScreen pushes the current screen onto the stack for submenus; Esc pops back
    public void PushScreen(Screen screen) => _screens?.PushScreen(screen);

    //PopScreen pops back to the previous level; if empty, closes the current screen
    public void PopScreen() => _screens?.PopScreen();

    public MinecraftClient(GameConfig config, VulkanGuiApp? gpuApp = null, Connection? connection = null, ReloadableServerResources? rsr = null, ResourceManager? resourceManager = null, ClientLanguage? language = null, PackRepository? packRepository = null)
    {
        Config = config;
        KeyBindings.Load();
        _gpuApp = gpuApp;
        _connection = connection;
        //The local player binds itself to the client level through AttachEntity, which is what gives it collisions
        Player = new LocalPlayer(_level);
        if (connection is not null) Player.Connection = connection;
        _rsr = rsr;
        _resourceManager = resourceManager;
            _language = language;
            _packRepository = packRepository;
            _telemetryManager = new ClientTelemetryManager(AppContext.BaseDirectory,
                () => true, () => TelemetryOptInExtra);
        //With a GpuApp, create a ScreenManager to own the window control tree
        _screens = gpuApp is not null ? new ScreenManager(this, gpuApp.Window) : null;
        if (gpuApp is not null && _screens is not null)
        {
            //Subscribe to the swapchain-recreated event so on window resize ScreenManager re-layouts the current Screen
            gpuApp.SwapchainRecreated += () => _screens.Resized();
            //Raw key and mouse events must reach the screen manager; a missed subscription would prevent Esc/F3/number keys/Q and mouse clicks from reaching a Screen
            gpuApp.RawKeyDown += _screens.HandleRawKeyDown;
            gpuApp.RawKeyDown += _input.KeyDown;
            gpuApp.RawKeyUp += _input.KeyUp;
            gpuApp.RawMouseDown += _screens.HandleRawMouseDown;
            gpuApp.RawMouseUp += _screens.HandleRawMouseUp;
            gpuApp.RawMouseMove += _screens.HandleRawMouseMove;
            //Mouse look deltas only arrive while the cursor is captured; focus loss releases the capture
            gpuApp.RawMouseDelta += OnMouseDelta;
            gpuApp.FocusChanged += OnWindowFocusChanged;
        }
        //Menu feedback and world sounds share one OpenAL device; a missing audio device must not stop the client
        //NC_DISABLE_UI_SOUND isolates audio from GPU crashes during diagnostics
        if (gpuApp is not null && Environment.GetEnvironmentVariable("NC_DISABLE_UI_SOUND") != "1")
        {
            try
            {
                _sounds = new SoundManager(_resourceManager);
                GuiButton.ClickSound = _sounds.PlayUiClick;
                GuiButton.HoverSound = _sounds.PlayUiHover;
                ClientGamePacketListenerImpl.SoundReceived += OnSoundReceived;
                ClientGamePacketListenerImpl.SoundStopped += OnSoundStopped;
            }
            catch (Exception ex)
            {
                Log.Warning($"Sound initialization failed: {ex.Message}");
            }
        }
        //The world render chain is built by the startup loading stage rather than a swapchain event, so the loading
        //overlay has real work to show; EnsureWorldRenderer stays idempotent for callers that run it more than once
        ClientGamePacketListenerImpl.ParticleReceived += OnParticleReceived;
        ClientGamePacketListenerImpl.ExplosionReceived += OnExplosionReceived;
        ClientGamePacketListenerImpl.EntityEffectReceived += OnEntityEffectReceived;
        Current = this;
    }

    //EnsureWorldRenderer builds the block atlas and LevelRenderer into gpuApp the first time the swapchain is ready
    //If atlas building fails, the placeholder texture remains and world rendering still works; mesh textures use the placeholder color
    private void EnsureWorldRenderer()
    {
        if (_worldRendererInitialized) return;
        //The Vulkan app publishes its device once the swapchain exists; retry on a later tick instead of latching a failure
        if (_gpuApp is null || _resourceManager is null || _gpuApp.Device is null) return;
        _worldRendererInitialized = true;
        try
        {
            var collector = new BlockTextureCollector(_resourceManager);
            var sprites = collector.Collect();
            BlockTextureAtlas? atlas = null;
            if (sprites.Count > 0)
            {
                atlas = new BlockTextureAtlas(_gpuApp.Device, 2048);
                if (!atlas.Build(sprites))
                {
                    atlas.Dispose();
                    atlas = null;
                    Log.Warning($"Block texture atlas has {sprites.Count} sprites exceeding the limit, build failed, falling back to placeholder");
                }
            }
            else
            {
                Log.Warning("Block texture collection is empty, skipping real atlas injection and using placeholder texture");
            }
            if (atlas is not null)
            {
                _gpuApp.SetBlockAtlas(atlas);
                _lightTexture = new LightTexture(_gpuApp.Device);
                _gpuApp.SetLightmap(_lightTexture);
                Log.Info($"Block texture atlas built sprite={sprites.Count}");
            }
            NacreCraft.Client.Render.Entity.EquipmentAssets.Reload(_resourceManager);
            var loader = new BlockModelLoader(_resourceManager);
            var baker = new BlockModelBaker(atlas ?? PlaceholderAtlas);
            var mapper = new BlockStateModelMapper(_resourceManager, loader, baker);
            //Inject the light sampler; mesh vertex light attributes fetch chunk light from ClientLevel
            var fluidRenderer = new FluidRenderer(FluidStateModelSet.Create(baker.Materials));
            var fluidView = new ClientFluidBlockView(_level);
            var builder = new ChunkMeshBuilder(mapper, new ChunkLightSampler(_level), fluidRenderer, fluidView);
            //The device constructor exposes GpuBufferPool.Device, which RenderRegion needs for its staging uploads
            var pool = new GpuBufferPool(_gpuApp.Device);
            //Keep mesh building well below the render thread's core budget; fourteen normal-priority workers
            //starved the main thread during the join burst and made the client stall before anything appeared
            _worldDispatcher = new SectionRenderDispatcher(_level, builder, pool,
                workerCount: Math.Min(4, Math.Max(2, Environment.ProcessorCount / 2)));
            _worldDispatcher.Start();
            _worldRenderer = new LevelRenderer(_level, _camera, _worldDispatcher, pool);
            _worldRenderer.Gizmos = DebugGizmos;
            //The entity render dispatcher is created along with world rendering
            //Dropped items hold their own model mapper instance; the background mesh-building thread already uses that mapper's cache dictionary, and sharing it would cause concurrent reads/writes
            var entityDispatcher = new EntityRenderDispatcher(pool, _gpuApp.Device);
            EntityRenderers.RegisterBuiltin(entityDispatcher,
                new BlockStateModelMapper(_resourceManager, loader, baker));
            if (Environment.GetEnvironmentVariable("NC_DEBUG_ENTITIES") == "1")
                entityDispatcher.Register("nc:debug_quad", new NacreCraft.Client.Render.Entity.DebugQuadRenderer());
            _worldRenderer.EntityDispatcher = entityDispatcher;
            //The moving block pass holds its own model mapper and mesh builder; the background mesh-building thread already uses that mapper's cache dictionary
            _worldRenderer.MovingBlocks = new MovingBlockRenderer(_level,
                new ChunkMeshBuilder(new BlockStateModelMapper(_resourceManager, loader, baker),
                    new ChunkLightSampler(_level), fluidRenderer, fluidView), pool);
            _worldRenderer.Particles = _particles;
            _gpuApp.SetLevelRenderer(_worldRenderer);
            Log.Info("World render pipeline created");
        }
        catch (Exception ex)
        {
            Log.Warning($"World render pipeline creation failed {ex}");
        }
    }

    //PlaceholderAtlas placeholder used when the atlas is absent, avoiding a null reference in BlockModelBaker
    //sprite UV covers the whole [0,1] image; the mesh samples the placeholder texture as a solid color
    private static ITextureAtlas PlaceholderAtlas => new PlaceholderTextureAtlas();

    //PlaceholderTextureAtlas placeholder atlas mapping all texture names to the same 16x16 sprite
    private sealed class PlaceholderTextureAtlas : ITextureAtlas
    {
        //16x16 sprite covers the full UV of a 16x16 atlas
        private static readonly TextureAtlasSprite s_sprite =
            new("placeholder", 0, 0, 16, 16, 16, 16, null);

        public TextureAtlasSprite? GetSprite(string name) => s_sprite;
    }

    //ConnectServer: a background thread connects to the server; on success it holds the Connection and goes Login->Configuration->Play
    //On entering the world it switches to GameScreen; network chunks load into ClientLevel via ClientGamePacketListenerImpl
    public void ConnectServer(string host, int port)
    {
        Log.Info($"Connecting to server {host}:{port}");
        ClientConnector.Connect(host, port, _level, Player,
            onJoinWorld: () =>
            {
                SubmitGui(() => _screens?.SetScreen(new GameScreen()));
                Log.Info("Entered game, switching to GameScreen");
            },
            onConnected: conn =>
            {
                _connection = conn;
                //The player starts sending movement packets only once the play connection exists
                Player.Connection = conn;
                Player.ResetAck();
                //A new connection starts a new world telemetry session; the old one is closed first
                _worldTelemetry?.OnDisconnect();
                _worldTelemetry = _telemetryManager.CreateWorldSessionManager(false, null, null, Guid.NewGuid());
                _worldTelemetry.OnPlayerInfoReceived(GameType.ById(Player.GameMode) ?? GameType.Survival, false);
                if (conn.Listener is ClientGamePacketListenerImpl listener)
                {
                    //The container screen is switched in a network callback; the network layer does not know the GUI layer, and the row count is decided by the menu type
                    //Only chest types have a ready screen; crafting-table-style screens are not done yet, so unrecognized types do not open a screen to avoid wrongly opening a chest
                    listener.OnOpenScreen = packet =>
                    {
                        if (ChestScreen.IsChestKind(packet.Kind))
                            SubmitGui(() => _screens?.SetScreen(new ChestScreen(packet.Title, ChestScreen.RowsFor(packet.Kind))));
                    };
                    listener.OnContainerClose = () =>
                    {
                        SubmitGui(() =>
                        {
                            if (_screens?.Current is ChestScreen) _screens.SetScreen(new GameScreen());
                        });
                    };
                }
            },
            onFailed: reason => Log.Error($"Failed to connect to server {reason}"));
    }

    //SaveOptions writes the current GameConfig so options screens take effect on the next launch
    public void SaveOptions() => Config.Save(AppPaths.OptionsPath);

    //DisconnectToTitle closes the play connection and returns to the main menu
    //The world renderer keeps its last chunks until the next connection replaces them, matching the current
    //single-world client lifecycle; the connection and telemetry session are ended immediately
    public void DisconnectToTitle()
    {
        if (_connection is { } connection)
        {
            connection.Disconnect("Disconnected");
            _connection = null;
        }
        Player.Connection = null;
        _sounds?.StopAll();
        _worldTelemetry?.OnDisconnect();
        _worldTelemetry = null;
        SubmitGui(() => _screens?.SetScreen(new TitleScreen()));
    }

    //Running whether currently in the main loop
    public bool Running => _running;

    //FrameCount accumulated frame count, for diagnostics
    public long FrameCount => _frameCount;

    //TelemetryManager device-level telemetry, disabled at compile time in the default build
    public ClientTelemetryManager TelemetryManager => _telemetryManager;

    //TelemetryOptInExtra extra telemetry switch, mirrors the vanilla option; no settings UI yet
    public bool TelemetryOptInExtra { get; set; }

    //GetFps frames per second over the last one-second window
    public int GetFps() => _currentFps;

    //GetFrameTimeNs duration of the previous client tick in nanoseconds
    public long GetFrameTimeNs() => _lastFrameTimeNs;

    //SleepBudgetMillis per-frame sleep budget; tests set 0 to speed up, production uses the 16ms default
    //Only effective in Headless mode; window-driven mode controls frame rate via vsync
    public int SleepBudgetMillis
    {
        get => _sleepBudgetMillis;
        set => _sleepBudgetMillis = Math.Max(0, value);
    }

    //CreateStartupOverlay builds the loading overlay covering the startup work
    //The world render chain decodes every block texture and takes a noticeable while, so it runs on a background
    //thread and the overlay polls it; the title screen is already up underneath, so the fade out lands on it
    private LoadingOverlay? CreateStartupOverlay()
    {
        if (_screens is null || _gpuApp is null) return null;
        var worldBuild = Task.Run(async () =>
        {
            //The Vulkan device is published only once the window loop starts; wait for it before touching GPU resources
            while (_gpuApp.Device is null) await Task.Delay(50);
            EnsureWorldRenderer();
        });
        var stages = new List<(string Label, Func<float>)>
        {
            //The background build reports no intermediate progress, so the bar holds until it lands
            ("world", () => worldBuild.IsCompleted ? 1f : 0f)
        };
        //Startup does not fade in, matching vanilla where only a manual reload passes fadeIn true
        //A fade in would start at a low alpha and let the title screen show through before the cover lands
        return new LoadingOverlay(_gpuApp.Window, RegisterLogoTexture, stages, fadeIn: false);
    }

    //RegisterLogoTexture loads the Mojang Studios logo the loading overlay draws
    private int RegisterLogoTexture()
        => _gpuApp?.RegisterTexture(Identifier.WithDefaultNamespace("textures/gui/title/mojangstudios.png")) ?? 0;

    //ReloadResourcePacks re-discovers the pack sources, rebuilds the resource manager and runs the listener chain
    //maps to vanilla Minecraft.reloadResourcePacks: the work runs inside a loading overlay instead of blocking the caller
    public void ReloadResourcePacks()
    {
        if (_packRepository is null || _rsr is null || _resourceManager is null) return;
        //Without a window there is no overlay to cover the work, so the chain runs inline
        if (_screens is null || _gpuApp is null)
        {
            ApplyPackSelection();
            _rsr.Reload();
            return;
        }
        //A second request while an overlay is already up is dropped, mirroring vanilla pendingReload
        if (_screens.Overlay is LoadingOverlay) return;
        ReloadInstance? reload = null;
        var stages = new List<(string Label, Func<float>)>
        {
            ("packs", () =>
            {
                if (reload is null)
                {
                    ApplyPackSelection();
                    reload = _rsr.BeginReload();
                }
                reload.Pump();
                if (!reload.IsDone) return reload.ActualProgress;
                reload.CheckExceptions();
                _rsr.FinishReload();
                return 1f;
            })
        };
        _screens.SetOverlay(new LoadingOverlay(_gpuApp.Window, () => 0, stages, OnResourceReloadFinished));
    }

    //ApplyPackSelection re-discovers the sources, applies the saved selection and rebuilds the resource manager
    //The selection is written back without the fixed-position entries, matching vanilla Options.updateResourcePacks
    private void ApplyPackSelection()
    {
        //The pack folder was scanned when the repository was built, so this only re-applies the selection
        //An explicit refresh is what picks up a pack dropped into resourcepacks/ while the game is running
        _packRepository!.SetSelected(Config.ResourcePacks);
        _resourceManager!.SetPacks(_packRepository.Selected);
        Config.ResourcePacks = _packRepository.Selected.Where(p => !p.IsFixedPosition).Select(p => p.Id).ToList();
        Config.Save(AppPaths.OptionsPath);
        Log.Info($"Resource packs reloaded: available={_packRepository.Available.Count} selected={_packRepository.Selected.Count}");
    }

    //OnResourceReloadFinished refreshes whatever mirrors the pack contents now that the chain is done
    private void OnResourceReloadFinished()
    {
        //GUI textures and fonts come from packs too, so their caches go first
        _gpuApp?.ReloadResources();
        //sounds.json is pack data as well; rebuilding the registry also drops decoded buffers from the old packs
        _sounds?.Reload();
        _screens?.RebuildCurrent();
    }

    //Submit queues work to run on the tick thread, maps to vanilla Minecraft.submit(Runnable)
    //Any thread may call it, which is what lets external code touch client state without racing the render thread
    public void Submit(System.Action task) => _pendingTasks.Enqueue(task);

    //SubmitGui queues work to run on the render thread before the next frame is built
    //Used by game logic that opens or closes screens, since the control tree is owned by the render thread
    public void SubmitGui(System.Action task) => _guiTasks.Enqueue(task);

    //RunQueuedTasks drains the queued work, maps to vanilla BlockableEventLoop.runAllTasks
    //A failing task is logged and dropped so one bad task cannot stall the loop
    private void RunQueuedTasks()
    {
        while (_pendingTasks.TryDequeue(out var task))
        {
            try
            {
                task();
            }
            catch (Exception ex)
            {
                Log.Warning($"Queued client task failed: {ex}");
            }
        }
    }

    //Run main loop entry; blocks the calling thread until Stop is called
    //With gpuApp, Render goes through the window loop and Tick is dispatched by FrameTick from gpuApp's internal Tick thread
    //Without gpuApp it runs while+sleep at 60 FPS for Headless tests
    public void Run()
    {
        if (_running) return;
        _running = true;
        if (_gpuApp is not null)
        {
            Log.Info($"NacreCraft client window-driven mode started render distance {Config.RenderDistance} FOV {Config.Fov}");
            //The title screen goes up first and the loading overlay covers it, which is the order vanilla uses
            //The overlay then fades out onto an already built screen instead of revealing the empty background first
            //NC_START_SCREEN is a development shortcut for opening one menu directly during UI work
            Screen startScreen = Environment.GetEnvironmentVariable("NC_START_SCREEN") switch
            {
                "multiplayer" => new MultiplayerScreen(),
                "options" => new OptionsScreen(),
                "video" => new VideoSettingsScreen(),
                "sound" => new SoundSettingsScreen(),
                "controls" => new ControlsScreen(),
                "keybindings" => new KeyBindingsScreen(),
                "resourcepacks" => new ResourcePacksScreen(),
                "language" => new LanguageScreen(),
                "game" => new GameScreen(),
                _ => new TitleScreen()
            };
            _screens?.SetScreen(startScreen);
            _screens?.SetOverlay(CreateStartupOverlay());
            _gpuApp.FrameTick += OnGameTick;
            _gpuApp.GuiTick += OnGuiTick;
            try
            {
                _gpuApp.Run();
            }
            finally
            {
                _gpuApp.FrameTick -= OnGameTick;
                _gpuApp.GuiTick -= OnGuiTick;
                _running = false;
                Log.Info($"NacreCraft client window-driven loop exited, total frames {_frameCount}");
            }
            return;
        }
        Log.Info($"NacreCraft client headless mode started render distance {Config.RenderDistance} FOV {Config.Fov}");
        var watch = Stopwatch.StartNew();
        try
        {
            while (_running)
            {
                var frameStart = watch.Elapsed;
                GameTick(TargetFrameMillis / 1000.0);
                if (_sleepBudgetMillis > 0)
                {
                    var elapsed = (int)(watch.Elapsed - frameStart).TotalMilliseconds;
                    var remaining = _sleepBudgetMillis - elapsed;
                    if (remaining > 0) Thread.Sleep(remaining);
                }
            }
        }
        finally
        {
            _running = false;
            Log.Info($"NacreCraft client headless loop exited, total frames {_frameCount}");
        }
    }

    //OnGameTick runs on the Tick thread: world logic only
    //The GUI is not touched here, so the tick rate never gates how often the picture changes
    private void OnGameTick(double delta) => GameTick(delta);

    //IsGameInputActive true while the game screen owns input with no overlay covering it
    private bool IsGameInputActive => _screens is { Overlay: null } && _screens.Current is GameScreen;

    //ApplyMouseCapture keeps the cursor mode in sync with the active screen and window focus
    //Releasing also drops held keys, so returning from a menu does not resume stale movement
    private void ApplyMouseCapture()
    {
        //Poll the real window focus instead of trusting only the focus callback; a background window must never hold the cursor
        var focused = _gpuApp?.IsWindowFocused ?? _windowFocused;
        _windowFocused = focused;
        var capture = IsGameInputActive && focused;
        if (capture == _mouseCaptured) return;
        _mouseCaptured = capture;
        if (!capture) _input.Clear();
        _gpuApp?.SetMouseCaptured(capture);
    }

    //OnMouseDelta applies raw look movement to the local player, using the vanilla sensitivity curve
    //NC's 0.1..2.0 slider maps 1.0 to vanilla's default 0.5; dx turns and dy pitches, with down meaning look down
    private void OnMouseDelta(int dx, int dy)
    {
        if (!IsGameInputActive || Player is null) return;
        var sensitivity = Math.Clamp(Config.MouseSensitivity * 0.5f, 0f, 1f);
        var curve = sensitivity * 0.6f + 0.2f;
        var scale = curve * curve * curve * 8f * 0.15f;
        lock (_lookLock)
        {
            _pendingLookYaw += dx * scale;
            //Screen-space Y grows downward and so does vanilla XRot, so a downward move increases pitch
            _pendingLookPitch += dy * scale;
        }
    }

    //ConsumePendingLook applies the accumulated mouse movement on the tick thread
    private void ConsumePendingLook()
    {
        float yaw, pitch;
        lock (_lookLock)
        {
            yaw = _pendingLookYaw;
            pitch = _pendingLookPitch;
            _pendingLookYaw = 0f;
            _pendingLookPitch = 0f;
        }
        if (yaw != 0f || pitch != 0f) Player.AddRotation(yaw, pitch);
    }

    //OnWindowFocusChanged records focus; the next tick releases or reacquires the captured cursor
    private void OnWindowFocusChanged(bool focused) => _windowFocused = focused;

    //OnSoundReceived only queues the packet; the network thread must not touch the level or OpenAL
    private void OnSoundReceived(NacreCraft.Client.Network.Protocol.Game.ClientPacketState.SoundEventRecord record)
        => _pendingSoundPackets.Enqueue(record);

    //OnSoundStopped queues a server stop command for the render thread
    private void OnSoundStopped(NacreCraft.Registry.Identifier? name, NacreCraft.Registry.SoundSource? source)
        => _pendingSoundStops.Enqueue((name, source));

    //DrainSoundPackets resolves entity-bound sounds on the tick thread and hands playback to the sound manager
    private void DrainSoundPackets()
    {
        while (_pendingSoundPackets.TryDequeue(out var record))
        {
            if (_sounds is null) continue;
            var position = new NacreCraft.Primitives.Vec3(record.X, record.Y, record.Z);
            if (record.EntityId != 0 && _level.TryGetEntity(record.EntityId, out var entity) && entity is not null)
                position = entity.Pos;
            _sounds.Play(record.Sound, record.Source, position, record.Volume, record.Pitch);
        }
    }

    //OnParticleReceived/OnExplosionReceived/OnEntityEffectReceived only enqueue on the network thread
    private void OnParticleReceived(ClientPacketState.ParticleEventRecord record) => _pendingParticles.Enqueue(record);
    private void OnExplosionReceived(ClientPacketState.ExplosionEventRecord record) => _pendingExplosions.Enqueue(record);
    private void OnEntityEffectReceived(int entityId, byte eventId) => _pendingEntityEffects.Enqueue((entityId, eventId));

    //DrainParticlePackets feeds queued particle bursts, explosions and entity events into the particle engine
    private void DrainParticlePackets(double delta)
    {
        while (_pendingParticles.TryDequeue(out var record))
        {
            if (record.Particle is not NacreCraft.Game.World.Particle.ParticleOptions options) continue;
            _particles.Spawn(options, record.X, record.Y, record.Z, record.XDist, record.YDist, record.ZDist,
                record.MaxSpeed, record.Count, record.OverrideLimiter);
        }
        while (_pendingExplosions.TryDequeue(out var explosion))
        {
            var particle = explosion.ExplosionParticle as NacreCraft.Game.World.Particle.ParticleOptions;
            var blockParticles = explosion.BlockParticles
                as IReadOnlyList<NacreCraft.Game.Network.Protocol.Game.ExplosionParticleInfo>;
            _particles.SpawnExplosion(explosion.X, explosion.Y, explosion.Z, explosion.Radius, explosion.BlockCount,
                particle, blockParticles);
        }
        while (_pendingEntityEffects.TryDequeue(out var effect))
        {
            if (!_level.TryGetEntity(effect.EntityId, out var entity) || entity is null) continue;
            _particles.SpawnFromEvent(effect.EventId, entity.Pos.X, entity.Pos.Y + 1.0, entity.Pos.Z);
        }
    }

    //UpdateSoundListener places the OpenAL listener at the player's eyes, oriented like the camera
    private void UpdateSoundListener()
    {
        if (_sounds is null) return;
        var eye = Player.GetEyePosition();
        var forward = _camera.Forward;
        var up = _camera.Up;
        _sounds.SetListenerTransform(new ListenerTransform(
            new NacreCraft.Primitives.Vec3(eye.X, eye.Y, eye.Z),
            new NacreCraft.Primitives.Vec3(forward.X, forward.Y, forward.Z),
            new NacreCraft.Primitives.Vec3(up.X, up.Y, up.Z)));
    }

    //OnGuiTick runs on the Render thread: input, layout, widget animation and screen updates
    //Vanilla updates widgets inside renderWidget for the same reason, so hover and animation track the frame rate
    private void OnGuiTick(double delta) => GuiTick(delta);

    //GameTick world logic, decoupled from the GUI since the render thread owns the widget tree
    private void GameTick(double delta)
    {
        using var trace = ClientTrace.BeginScope("tick", "game");
        //Queued work runs early in the tick, the same place vanilla Minecraft.runTick calls runAllTasks
        RunQueuedTasks();
        //Screen switches land through the GUI queue, so the capture follows whatever screen is active now
        ApplyMouseCapture();
        _connection?.Tick();
        DrainSoundPackets();
        DrainParticlePackets(delta);
        _particles.Tick(delta);
        //The local world advances one frame after packet processing, converting this frame to a number of ticks by the server-sent tick rate
        //When the server is frozen it does not advance ticks, so entity animation stops
        _level.Tick(delta);
        //Movement input is active only when playing; a menu or overlay freezes the held inputs
        var inputActive = IsGameInputActive;
        _input.ApplyTo(Player, inputActive);
        TickLocalPlayer();
        ConsumePendingLook();
        //Sky brightness currently has no client time source, constant noon; it will be computed from time once time sync is added
        _lightTexture?.Update(1.0f);
        UpdateCamera();
        UpdateSoundListener();
        UpdateRenderState();
        if (Environment.GetEnvironmentVariable("NC_DEBUG_GIZMOS") == "1")
            EmitDebugGizmos();
        TrackFrameTiming();
        _worldTelemetry?.Tick();
        _frameCount++;
    }

    private bool _debugGizmosLogged;

    //UpdateRenderState publishes the window/options/camera snapshot the renderers read each frame
    private void UpdateRenderState()
    {
        if (GpuApp is not { } app) return;
        var state = app.RenderState;
        state.WindowRenderState.Width = app.Window.SurfaceWidth;
        state.WindowRenderState.Height = app.Window.SurfaceHeight;
        state.WindowRenderState.GuiScale = app.Window.GuiScale;

        state.OptionsRenderState.RenderDistance = Config.RenderDistance;
        state.OptionsRenderState.Fov = Config.Fov;
        state.OptionsRenderState.GlintSpeed = 0.5;

        var camera = state.LevelRenderState.CameraRenderState;
        var pos = _camera.Position;
        camera.Pos = new NacreCraft.Primitives.Vec3(pos.X, pos.Y, pos.Z);
        camera.BlockPos = new NacreCraft.Primitives.BlockPos(
            (int)MathF.Floor(pos.X), (int)MathF.Floor(pos.Y), (int)MathF.Floor(pos.Z));
        camera.XRot = _camera.XRot;
        camera.YRot = _camera.YRot;
        camera.Orientation = _camera.Rotation;
        camera.ProjectionMatrix = _camera.GetProjectionMatrix();
        camera.ViewRotationMatrix = _camera.GetViewMatrix();
        camera.HudFov = Config.Fov;
        camera.Initialized = true;
        state.LevelRenderState.GameTime = _level.TickCount;
    }

    //EmitDebugGizmos diagnostic: a red box and a line around the local player, enabled with NC_DEBUG_GIZMOS=1
    //It exists to exercise the RenderType/gizmo draw path until real gizmo producers are ported
    private void EmitDebugGizmos()
    {
        var pos = Player.Pos;
        if (!_debugGizmosLogged)
        {
            _debugGizmosLogged = true;
            Log.Info("Debug gizmos enabled at " + pos.X.ToString("F1") + "," + pos.Y.ToString("F1") + "," + pos.Z.ToString("F1"));
        }
        using var scope = NacreCraft.Game.Gizmos.Gizmos.WithCollector(DebugGizmos);
        NacreCraft.Game.Gizmos.Gizmos.Cuboid(
            new NacreCraft.Primitives.AABB(pos.X - 1.0, pos.Y, pos.Z - 1.0, pos.X + 1.0, pos.Y + 2.0, pos.Z + 1.0),
            NacreCraft.Game.Gizmos.GizmoStyle.Stroke(unchecked((int)0xFFFF3040)));
        NacreCraft.Game.Gizmos.Gizmos.Line(pos,
            new NacreCraft.Primitives.Vec3(pos.X, pos.Y + 3.0, pos.Z), unchecked((int)0xFF40FF80));
    }

    //TrackFrameTiming keeps the rolling FPS window and the last frame duration used by the telemetry samplers
    private void TrackFrameTiming()
    {
        var now = Stopwatch.GetTimestamp();
        if (_lastFrameTimestamp != 0)
            _lastFrameTimeNs = (long)((now - _lastFrameTimestamp) * (1_000_000_000.0 / Stopwatch.Frequency));
        _lastFrameTimestamp = now;

        if (_fpsWindowStartTimestamp == 0) _fpsWindowStartTimestamp = now;
        _fpsWindowFrames++;
        var elapsed = now - _fpsWindowStartTimestamp;
        if (elapsed < Stopwatch.Frequency) return;

        _currentFps = (int)(_fpsWindowFrames * (double)Stopwatch.Frequency / elapsed);
        _fpsWindowFrames = 0;
        _fpsWindowStartTimestamp = now;
    }

    //TickLocalPlayer advances the local player physics once per world tick
    //The world tick already follows the server tick rate, so a frozen world stops the player too instead of drifting ahead
    private void TickLocalPlayer()
    {
        var elapsed = _level.TickCount - _lastPlayerTickCount;
        if (elapsed <= 0) return;
        _lastPlayerTickCount = _level.TickCount;
        //A frame that catches up many ticks still runs only a few steps, a long stall must not replay hundreds of them
        for (var i = 0; i < Math.Min(elapsed, 10); i++) Player.ClientTick();
    }

    //GuiTick input dispatch, layout and control animation for one rendered frame
    private void GuiTick(double delta)
    {
        using var trace = ClientTrace.BeginScope("render", "gui");
        //Screen switches queued by game logic land before input, so a frame never sees a half-replaced tree
        while (_guiTasks.TryDequeue(out var task))
        {
            try
            {
                task();
            }
            catch (Exception ex)
            {
                Log.Warning($"Queued gui task failed: {ex}");
            }
        }
        _gpuApp?.PollInput();
        _screens?.ProcessLayoutIfDirty();
        _gpuApp?.Window.Update(delta);
        _screens?.Tick();
        //Server stop commands are applied on the render thread, then queued playback and finished channels are serviced
        while (_pendingSoundStops.TryDequeue(out var stop)) _sounds?.Stop(stop.Name, stop.Source);
        _sounds?.Tick();
    }

    //UpdateCamera updates the camera from the local player position/orientation and the perspective from Config.Fov/RenderDistance
    //Before the player position is synced, uses a default spawn-point top-down view so there is something on screen at start
    private void UpdateCamera()
    {
        if (_worldRenderer is null) return;
        var player = Player;
        _camera.SetPosition(new Vector3((float)player.Pos.X, (float)player.Pos.Y, (float)player.Pos.Z));
        _camera.SetRotation(player.YRot, player.XRot);
        var width = _gpuApp?.Window.SurfaceWidth ?? 800;
        var height = _gpuApp?.Window.SurfaceHeight ?? 600;
        var fov = Config.Fov * MathF.PI / 180f;
        var zFar = Math.Max(64f, Config.RenderDistance * 16f * 2f);
        _camera.UpdatePerspective(fov, width, height, 0.05f, zFar);
    }

    //Stop triggers main loop exit, called by window close or a ShutdownHook
    //In window-driven mode calls gpuApp.RequestClose so _window.Run exits
    public void Stop()
    {
        Log.Info("NacreCraft client received stop signal");
        _running = false;
        _shutdownCts.Cancel();
        _gpuApp?.RequestClose();
    }

    public void Dispose()
    {
        //Only the instance that registered itself may clear the slot, so a late dispose cannot hide a newer client
        if (ReferenceEquals(Current, this))
            Current = null;

        if (_gpuApp is not null && _screens is not null)
        {
            _gpuApp.RawKeyDown -= _screens.HandleRawKeyDown;
            _gpuApp.RawKeyDown -= _input.KeyDown;
            _gpuApp.RawKeyUp -= _input.KeyUp;
            _gpuApp.RawMouseDown -= _screens.HandleRawMouseDown;
            _gpuApp.RawMouseUp -= _screens.HandleRawMouseUp;
            _gpuApp.RawMouseMove -= _screens.HandleRawMouseMove;
            _gpuApp.RawMouseDelta -= OnMouseDelta;
            _gpuApp.FocusChanged -= OnWindowFocusChanged;
        }
            _worldTelemetry?.OnDisconnect();
            _worldTelemetry = null;
            _telemetryManager.Dispose();
            if (_sounds is not null)
            {
                ClientGamePacketListenerImpl.SoundReceived -= OnSoundReceived;
                ClientGamePacketListenerImpl.SoundStopped -= OnSoundStopped;
                GuiButton.ClickSound = null;
                GuiButton.HoverSound = null;
                _sounds.Dispose();
                _sounds = null;
            }
            _shutdownCts.Dispose();
            ClientGamePacketListenerImpl.ParticleReceived -= OnParticleReceived;
            ClientGamePacketListenerImpl.ExplosionReceived -= OnExplosionReceived;
            ClientGamePacketListenerImpl.EntityEffectReceived -= OnEntityEffectReceived;
            _worldRenderer?.Dispose();
            _particles.Dispose();
        _worldDispatcher?.Dispose();
        _connection?.Dispose();
        _gpuApp?.Dispose();
    }
}
