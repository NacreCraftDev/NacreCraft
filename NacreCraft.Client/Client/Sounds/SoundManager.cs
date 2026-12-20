using System.Collections.Concurrent;
using System.Text.Json;
using NacreCraft.Client.Blaze3d.Audio;
using NacreCraft.Logging;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Resources;

namespace NacreCraft.Client.Sounds;

//SoundManager client sound registry and OpenAL playback, maps to vanilla net.minecraft.client.sounds.SoundManager + SoundEngine
//Loads sounds.json from every resource pack namespace, resolves weighted sound definitions and plays them as static
//OpenAL buffers through the Blaze3d Library channel pool. Playback is render-thread confined: packet handlers and game
//code enqueue requests, Tick drains them on the thread that owns the OpenAL context so categories and the listener
//always see a consistent order
public sealed class SoundManager : IDisposable
{
    private const int MaxQueuedPlays = 512;
    private const int PlaysPerTick = 64;
    private const int FallbackSampleRate = 22050;

    private readonly ResourceManager? _resources;
    private readonly Library _library;
    private readonly Dictionary<Identifier, WeighedSoundEvents> _registry = new();
    //_buffers decoded PCM cache; a null value means the file was missing or undecodable and is not retried
    private readonly Dictionary<Identifier, SoundBuffer?> _buffers = new();
    private readonly List<ActiveSound> _active = new();
    private readonly ConcurrentQueue<PendingPlay> _pending = new();
    private readonly HashSet<Identifier> _missingEvents = new();
    private readonly HashSet<Identifier> _missingFiles = new();
    private readonly Random _random = new();
    private SoundBuffer? _fallbackClick;
    private volatile ListenerTransform _listenerTransform = ListenerTransform.Initial;
    private volatile bool _listenerDirty = true;
    private bool _disposed;

    private sealed record ActiveSound(Channel Channel, Identifier? EventId, SoundSource Source, bool Streaming);

    private readonly record struct PendingPlay(SoundEvent Sound, SoundSource Source, Vec3? Position,
        float Volume, float Pitch);

    public SoundManager(ResourceManager? resources)
    {
        ClientAudioSettings.Load();
        _resources = resources;
        _library = new Library();
        _library.Init(null, DeviceList.Query(), false);
        Reload();
    }

    public int EventCount => _registry.Count;
    public int ActiveCount => _active.Count;
    public string ChannelDebugString => _library.GetChannelDebugString();

    //Reload rebuilds the registry from every pack's sounds.json and drops decoded buffers, maps to SoundManager.apply
    //Called on the render thread as part of the resource reload chain
    public void Reload()
    {
        if (_disposed) return;
        StopAll();
        foreach (var buffer in _buffers.Values) buffer?.DiscardAlBuffer();
        _buffers.Clear();
        _registry.Clear();
        _missingEvents.Clear();
        _missingFiles.Clear();
        if (_resources is null) return;

        foreach (var ns in _resources.GetNamespaces(PackType.ClientResources))
        {
            var soundsJson = Identifier.FromNamespaceAndPath(ns, "sounds.json");
            var loaded = false;
            foreach (var resource in _resources.GetResourceStack(PackType.ClientResources, soundsJson))
            {
                loaded = true;
                try
                {
                    using var stream = resource.Open();
                    LoadSoundsJson(stream, ns);
                }
                catch (Exception ex)
                {
                    Log.Warning($"Invalid sounds.json in namespace {ns}: {ex.Message}");
                }
            }
            //Stripped test jars leave sounds.json out of the pack; the asset index fallback still has it
            if (!loaded && AssetObjectAudio.TryOpen(soundsJson, out var fallbackStream))
            {
                try
                {
                    using (fallbackStream)
                    {
                        if (fallbackStream is not null) LoadSoundsJson(fallbackStream, ns);
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"Invalid index sounds.json in namespace {ns}: {ex.Message}");
                }
            }
        }
        Log.Info($"Sound registry loaded: {_registry.Count} events");
        //Preload entries decode during the reload overlay instead of hitching the first time they play
        foreach (var registration in _registry.Values)
        {
            foreach (var sound in registration.PreloadSounds()) GetBuffer(sound);
        }
    }

    //LoadSoundsJson parses one pack's sounds.json; replace entries overwrite the event built so far
    private void LoadSoundsJson(Stream stream, string ns)
    {
        using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip
        });
        if (doc.RootElement.ValueKind != JsonValueKind.Object) return;
        foreach (var entry in doc.RootElement.EnumerateObject())
        {
            if (entry.Value.ValueKind != JsonValueKind.Object) continue;
            Identifier eventId;
            try
            {
                eventId = entry.Name.Contains(':')
                    ? Identifier.Parse(entry.Name)
                    : Identifier.FromNamespaceAndPath(ns, entry.Name);
            }
            catch (Exception)
            {
                continue;
            }

            var replace = entry.Value.TryGetProperty("replace", out var replaceElement)
                          && replaceElement.ValueKind == JsonValueKind.True;
            var subtitle = entry.Value.TryGetProperty("subtitle", out var subtitleElement)
                           && subtitleElement.ValueKind == JsonValueKind.String
                ? subtitleElement.GetString()
                : null;

            if (!replace && _registry.TryGetValue(eventId, out var existing))
            {
                AddSounds(entry.Value, existing);
                continue;
            }

            var registration = new WeighedSoundEvents(eventId, subtitle);
            AddSounds(entry.Value, registration);
            _registry[eventId] = registration;
        }
    }

    private void AddSounds(JsonElement entry, WeighedSoundEvents registration)
    {
        if (!entry.TryGetProperty("sounds", out var sounds) || sounds.ValueKind != JsonValueKind.Array) return;
        foreach (var element in sounds.EnumerateArray())
        {
            Sound? sound;
            try
            {
                sound = ParseSound(element);
            }
            catch (Exception)
            {
                continue;
            }
            if (sound is not null) registration.AddSound(sound);
        }
    }

    //ParseSound accepts the string shorthand or the full object form
    private static Sound? ParseSound(JsonElement element)
    {
        string? name;
        var volume = 1f;
        var pitch = 1f;
        var weight = 1;
        var stream = false;
        var preload = false;
        var attenuation = 16;
        var type = SoundType.File;

        if (element.ValueKind == JsonValueKind.String)
        {
            name = element.GetString();
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            name = element.TryGetProperty("name", out var nameElement) && nameElement.ValueKind == JsonValueKind.String
                ? nameElement.GetString()
                : null;
            if (element.TryGetProperty("volume", out var volumeElement) && volumeElement.TryGetDouble(out var volumeValue))
                volume = (float)volumeValue;
            if (element.TryGetProperty("pitch", out var pitchElement) && pitchElement.TryGetDouble(out var pitchValue))
                pitch = (float)pitchValue;
            if (element.TryGetProperty("weight", out var weightElement) && weightElement.TryGetInt32(out var weightValue))
                weight = weightValue;
            if (element.TryGetProperty("stream", out var streamElement) && streamElement.ValueKind == JsonValueKind.True)
                stream = true;
            if (element.TryGetProperty("preload", out var preloadElement) && preloadElement.ValueKind == JsonValueKind.True)
                preload = true;
            if (element.TryGetProperty("attenuation_distance", out var attenuationElement)
                && attenuationElement.TryGetInt32(out var attenuationValue))
                attenuation = attenuationValue;
            if (element.TryGetProperty("type", out var typeElement) && typeElement.ValueKind == JsonValueKind.String
                && typeElement.GetString() == "event")
                type = SoundType.Event;
        }
        else
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(name)) return null;
        var location = name.Contains(':') ? Identifier.Parse(name) : Identifier.WithDefaultNamespace(name);
        return new Sound(location,volume <= 0 ? 1f : volume, pitch <= 0 ? 1f : pitch,
            weight <= 0 ? 1 : weight, type, stream, preload, Math.Max(0, attenuation));
    }

    //SetListenerTransform publishes the listener for the next Tick; the game tick runs on another thread
    public void SetListenerTransform(ListenerTransform transform)
    {
        _listenerTransform = transform;
        _listenerDirty = true;
    }

    //Play queues a sound for the next render tick; safe to call from the network and tick threads
    public void Play(SoundEvent sound, SoundSource source, Vec3? position, float volume = 1f, float pitch = 1f)
    {
        if (_disposed || volume <= 0f) return;
        if (_pending.Count >= MaxQueuedPlays) return;
        _pending.Enqueue(new PendingPlay(sound, source, position, volume, pitch));
    }

    //PlayUiClick plays the vanilla button click immediately on the render thread, falling back to a synthesized click
    public void PlayUiClick()
    {
        if (_disposed) return;
        if (!PlayNow(SoundEvents.UiButtonClick, SoundSource.Ui, null, 0.35f, 1f))
            PlayFallbackClick(0.35f, 1f);
    }

    //PlayUiHover plays the click at a higher pitch and lower volume, the conventional menu hover feedback
    public void PlayUiHover()
    {
        if (_disposed) return;
        if (!PlayNow(SoundEvents.UiButtonClick, SoundSource.Ui, null, 0.14f, 1.35f))
            PlayFallbackClick(0.14f, 1.35f);
    }

    //Tick applies the listener, drains queued playback and recycles channels whose sound finished
    public void Tick()
    {
        if (_disposed) return;
        if (_listenerDirty)
        {
            _library.GetListener().SetTransform(_listenerTransform);
            _listenerDirty = false;
        }
        for (var i = 0; i < PlaysPerTick && _pending.TryDequeue(out var pending); i++)
        {
            PlayNow(pending.Sound, pending.Source, pending.Position, pending.Volume, pending.Pitch);
        }
        for (var i = _active.Count - 1; i >= 0; i--)
        {
            var active = _active[i];
            //Streaming sounds drain processed buffers every tick so playback does not run dry
            if (active.Streaming) active.Channel.UpdateStream();
            if (!active.Channel.Stopped()) continue;
            _library.ReleaseChannel(active.Channel);
            _active.RemoveAt(i);
        }
    }

    //PlayNow resolves the event and starts one channel; returns false when the event or audio file is unavailable
    private bool PlayNow(SoundEvent soundEvent, SoundSource source, Vec3? position, float volume, float pitch)
    {
        if (_disposed) return false;
        if (!_registry.TryGetValue(soundEvent.Location, out var registration))
        {
            if (_missingEvents.Add(soundEvent.Location))
                Log.Debug($"Sound event not found: {soundEvent.Location}");
            return false;
        }

        var definition = Resolve(registration.GetSound(_random), 0);
        if (definition is null) return false;

        var categoryVolume = ClientAudioSettings.GetEffectiveVolume(source);
        var finalVolume = Math.Clamp(volume * definition.Volume * categoryVolume, 0f, 1f);
        if (finalVolume <= 0f) return false;
        var finalPitch = Math.Clamp(pitch * definition.Pitch, 0.05f, 8f);
        var attenuation = (int)Math.Max(1f, soundEvent.FixedRange ?? definition.AttenuationDistance);

        bool started;
        if (definition.Stream)
        {
            //Long music tracks stream from disk instead of decoding the whole file into one static buffer
            var stream = OpenSoundStream(definition.FilePath);
            if (stream is null) return false;
            started = StartStreamingChannel(stream, source, position, finalVolume, finalPitch,
                soundEvent.Location, attenuation);
        }
        else
        {
            var buffer = GetBuffer(definition);
            if (buffer is null) return false;
            started = StartChannel(buffer, source, position, finalVolume, finalPitch,
                soundEvent.Location, attenuation);
        }
        if (!started) return false;
        Log.Debug($"Playing sound {soundEvent.Location} file={definition.FilePath} volume={finalVolume} pitch={finalPitch}");
        return true;
    }

    //Resolve follows event-typed entries to the concrete file they point at
    private Sound? Resolve(Sound? sound, int depth)
    {
        if (sound is null || depth > 8) return null;
        if (sound.Type == SoundType.File) return sound;
        if (!_registry.TryGetValue(sound.Location, out var referenced)) return null;
        return Resolve(referenced.GetSound(_random), depth + 1);
    }

    //GetBuffer decodes an Ogg file once and caches the PCM; missing files are cached as null
    private SoundBuffer? GetBuffer(Sound sound)
    {
        var path = sound.FilePath;
        if (_buffers.TryGetValue(path, out var cached)) return cached;
        var stream = OpenSoundStream(path);
        if (stream is null)
        {
            _buffers[path] = null;
            return null;
        }
        try
        {
            using (stream)
            {
                var decoded = OggAudioStream.DecodeAll(stream);
                var buffer = decoded is { } value ? new SoundBuffer(value.Pcm, value.Format) : null;
                _buffers[path] = buffer;
                return buffer;
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"Sound decode failed {path}: {ex.Message}");
            _buffers[path] = null;
            return null;
        }
    }

    //OpenSoundStream opens a sound asset from the pack, falling back to the launcher object store for stripped installs
    private Stream? OpenSoundStream(Identifier path)
    {
        if (_resources is not null)
        {
            var resource = _resources.GetResource(PackType.ClientResources, path);
            if (resource is not null) return resource.Open();
        }
        if (AssetObjectAudio.TryOpen(path, out var fallback)) return fallback;
        if (_missingFiles.Add(path)) Log.Debug($"Sound file not found: {path}");
        return null;
    }

    //StartChannel configures and plays one static buffer on a pooled source
    private bool StartChannel(SoundBuffer buffer, SoundSource source, Vec3? position,
        float volume, float pitch, Identifier? eventId, int attenuationDistance)
    {
        var channel = _library.AcquireChannel(Library.Pool.STATIC);
        if (channel is null) return false;
        ConfigureChannel(channel, position, volume, pitch, attenuationDistance);
        channel.AttachStaticBuffer(buffer);
        channel.Play();
        _active.Add(new ActiveSound(channel, eventId, source, Streaming: false));
        return true;
    }

    //StartStreamingChannel attaches an Ogg stream to a streaming-pool channel; Tick pumps its buffers
    private bool StartStreamingChannel(Stream stream, SoundSource source, Vec3? position,
        float volume, float pitch, Identifier? eventId, int attenuationDistance)
    {
        var channel = _library.AcquireChannel(Library.Pool.STREAMING);
        if (channel is null)
        {
            stream.Dispose();
            return false;
        }
        ConfigureChannel(channel, position, volume, pitch, attenuationDistance);
        try
        {
            channel.AttachBufferStream(new OggAudioStream(stream));
        }
        catch (Exception ex)
        {
            Log.Warning($"Sound stream failed: {ex.Message}");
            stream.Dispose();
            _library.ReleaseChannel(channel);
            return false;
        }
        channel.Play();
        _active.Add(new ActiveSound(channel, eventId, source, Streaming: true));
        return true;
    }

    //ConfigureChannel applies volume, pitch and positional attenuation shared by static and streaming playback
    private static void ConfigureChannel(Channel channel, Vec3? position, float volume, float pitch,
        int attenuationDistance)
    {
        channel.Stop();
        channel.SetPitch(pitch);
        channel.SetVolume(volume);
        channel.SetLooping(false);
        if (position is { } pos)
        {
            channel.SetRelative(false);
            channel.LinearAttenuation(Math.Max(1, attenuationDistance));
            channel.SetSelfPosition(pos);
        }
        else
        {
            channel.SetRelative(true);
            channel.DisableAttenuation();
        }
    }

    //PlayFallbackClick synthesizes a click when the resource pack has no ui.button.click asset
    private void PlayFallbackClick(float volume, float pitch)
    {
        _fallbackClick ??= new SoundBuffer(CreateClickPcm(),
            new AudioFormat(FallbackSampleRate, 16, 1, true));
        StartChannel(_fallbackClick, SoundSource.Ui, null, volume, pitch, null, 16);
    }

    //Stop stops every active sound matching the event id and/or category, maps to SoundManager.stop
    public void Stop(Identifier? sound, SoundSource? source)
    {
        for (var i = _active.Count - 1; i >= 0; i--)
        {
            var active = _active[i];
            if (sound is not null && active.EventId != sound) continue;
            if (source is not null && active.Source != source) continue;
            active.Channel.Stop();
            _library.ReleaseChannel(active.Channel);
            _active.RemoveAt(i);
        }
    }

    public void StopAll()
    {
        foreach (var active in _active)
        {
            active.Channel.Stop();
            _library.ReleaseChannel(active.Channel);
        }
        _active.Clear();
    }

    //CreateClickPcm builds a short decaying 660 Hz click, 16-bit signed mono
    private static byte[] CreateClickPcm()
    {
        const float duration = 0.035f;
        var sampleCount = (int)(FallbackSampleRate * duration);
        var data = new byte[sampleCount * sizeof(short)];
        for (var i = 0; i < sampleCount; i++)
        {
            var t = i / (float)FallbackSampleRate;
            var envelope = MathF.Exp(-t * 90f);
            var sample = MathF.Sin(2f * MathF.PI * 660f * t) * envelope * 0.5f;
            var value = (short)(sample * short.MaxValue);
            data[i * 2] = (byte)(value & 0xFF);
            data[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
        }
        return data;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopAll();
        foreach (var buffer in _buffers.Values) buffer?.DiscardAlBuffer();
        _buffers.Clear();
        _fallbackClick?.DiscardAlBuffer();
        _fallbackClick = null;
        _library.Cleanup();
    }
}
