using System.Numerics;
using NacreCraft.Client.Blaze3d.Systems;
using NacreCraft.Client.Blaze3d.Vertex;
using NacreCraft.Client.Blaze3d.Vulkan;
using NacreCraft.Client.Render;
using NacreCraft.Client.Render.Rendertype;
using NacreCraft.Game.World.Particle;
using NacreCraft.Registry;
using ExplosionParticleInfo = NacreCraft.Game.Network.Protocol.Game.ExplosionParticleInfo;

namespace NacreCraft.Client.Render.Particle;

//ParticleEngine client-side particle simulation and billboard rendering, maps to vanilla net.minecraft.client.particle.ParticleEngine
//Particles are simulated on the client tick thread and drawn as camera-facing colored quads through RenderTypes.DebugQuads,
//because NC does not ship particle atlas sprites yet; this keeps the packet -> simulation -> render pipeline wired without silent packet loss
public sealed class ParticleEngine : IDisposable
{
    private const int MaxParticles = 4000;

    private readonly List<ClientParticle> _particles = new();
    private readonly Random _random = new(0x5EED);
    private MultiBufferSource.BufferSource? _buffers;
    private bool _disposed;

    public int ActiveCount => _particles.Count;
    public bool HasContent => _particles.Count > 0;
    public int LastDrawCallCount { get; private set; }
    public int SpawnedTotal { get; private set; }

    public void Clear() => _particles.Clear();

    //Spawn adds one burst of particles from a ClientboundLevelParticlesPacket payload
    public void Spawn(ParticleOptions? options, double x, double y, double z,
        float xDist, float yDist, float zDist, float maxSpeed, int count, bool overrideLimiter = false)
    {
        if (_disposed || options is null || count <= 0) return;
        count = Math.Min(count, overrideLimiter ? MaxParticles : 400);
        for (var i = 0; i < count; i++)
        {
            if (_particles.Count >= MaxParticles) break;
            var px = x + (_random.NextDouble() - 0.5) * 2.0 * xDist;
            var py = y + (_random.NextDouble() - 0.5) * 2.0 * yDist;
            var pz = z + (_random.NextDouble() - 0.5) * 2.0 * zDist;
            var vx = (_random.NextDouble() - 0.5) * maxSpeed;
            var vy = (_random.NextDouble() - 0.5) * maxSpeed;
            var vz = (_random.NextDouble() - 0.5) * maxSpeed;
            AddParticle(options, px, py, pz, vx, vy, vz);
        }
    }

    //SpawnExplosion adds explosion smoke plus weighted block debris, maps to the client half of ClientboundExplodePacket
    public void SpawnExplosion(double x, double y, double z, float radius, int blockCount,
        ParticleOptions? explosionParticle, IReadOnlyList<ExplosionParticleInfo>? blockParticles)
    {
        var mainCount = Math.Clamp((int)(radius * radius * 6f), 8, 240);
        Spawn(explosionParticle, x, y, z, radius * 0.35f, radius * 0.35f, radius * 0.35f, radius * 0.6f, mainCount, true);
        if (blockParticles is null || blockParticles.Count == 0) return;
        var debris = Math.Clamp(blockCount, 0, 120);
        var totalWeight = 0;
        foreach (var info in blockParticles) totalWeight += Math.Max(1, info.Weight);
        for (var i = 0; i < debris && _particles.Count < MaxParticles; i++)
        {
            var pick = _random.Next(totalWeight);
            ExplosionParticleInfo chosen = blockParticles[0];
            foreach (var info in blockParticles)
            {
                pick -= Math.Max(1, info.Weight);
                if (pick < 0) { chosen = info; break; }
            }
            var px = x + (_random.NextDouble() - 0.5) * radius * 0.8;
            var py = y + (_random.NextDouble() - 0.5) * radius * 0.8;
            var pz = z + (_random.NextDouble() - 0.5) * radius * 0.8;
            var speed = Math.Max(0.05f, chosen.Speed);
            AddParticle(chosen.Particle, px, py, pz,
                (_random.NextDouble() - 0.5) * speed, (_random.NextDouble() - 0.5) * speed,
                (_random.NextDouble() - 0.5) * speed, Math.Max(0.4f, chosen.Scaling));
        }
    }

    //SpawnFromEvent maps common entity events and level events to particle bursts at a position
    public void SpawnFromEvent(byte eventId, double x, double y, double z)
    {
        if (_disposed) return;
        ParticleOptions? option = eventId switch
        {
            69 => Simple(ParticleTypes.Smoke),
            39 => Simple(ParticleTypes.Smoke),
            4 => Simple(ParticleTypes.Smoke),
            21 => Simple(ParticleTypes.Smoke),
            _ => null,
        };
        if (option is null) return;
        var count = eventId == 69 ? 40 : eventId is 39 or 21 ? 12 : 4;
        Spawn(option, x, y, z, 0.35f, 0.35f, 0.35f, eventId == 69 ? 0.35f : 0.15f, count, true);
    }

    //SpawnBlockBreak emits a small burst for block destroy/break level events
    public void SpawnBlockBreak(int kind, int x, int y, int z)
    {
        if (_disposed) return;
        var option = Simple(ParticleTypes.Smoke);
        if (option is null) return;
        var count = kind == 2001 ? 12 : 6;
        Spawn(option, x + 0.5, y + 0.5, z + 0.5, 0.35f, 0.35f, 0.35f, 0.2f, count, true);
    }

    private static SimpleParticleOption? Simple(SimpleParticleType? type)
        => type is null ? null : new SimpleParticleOption(type);

    private void AddParticle(ParticleOptions options, double x, double y, double z, double vx, double vy, double vz,
        float sizeScale = 1f)
    {
        var (color, size) = StyleOf(options);
        var lifetime = 10 + _random.Next(14);
        if (IsOption(options, ParticleTypes.Explosion)) lifetime = 8 + _random.Next(8);
        else if (IsOption(options, ParticleTypes.Smoke)) lifetime = 14 + _random.Next(16);
        _particles.Add(new ClientParticle
        {
            Options = options,
            X = x, Y = y, Z = z,
            VelocityX = vx, VelocityY = vy, VelocityZ = vz,
            Color = color,
            Size = size * sizeScale,
            Age = 0,
            Lifetime = lifetime,
            Gravity = IsOption(options, ParticleTypes.Explosion) || IsOption(options, ParticleTypes.Smoke) ? 0.002f : 0.03f,
        });
        SpawnedTotal++;
    }

    private static bool IsOption(ParticleOptions options, SimpleParticleType? type)
        => type is not null && ReferenceEquals(options.Type, type);

    private static (int Color, float Size) StyleOf(ParticleOptions options)
    {
        switch (options)
        {
            case DustParticleOptions dust:
                return (dust.Color | unchecked((int)0xFF000000), 0.08f + dust.Scale * 0.12f);
            case DustColorTransitionOptions transition:
                return (transition.FromColor | unchecked((int)0xFF000000), 0.08f + transition.Scale * 0.12f);
            case ColorParticleOption color:
                return (color.Color | unchecked((int)0xFF000000), 0.14f);
            case SpellParticleOption spell:
                return (spell.Color | unchecked((int)0xFF000000), 0.12f);
            case PowerParticleOption:
                return (unchecked((int)0xFF70B8FF), 0.16f);
            default:
                break;
        }
        if (IsOption(options, ParticleTypes.Explosion)) return (unchecked((int)0xFFFFE0A0), 0.34f);
        if (IsOption(options, ParticleTypes.Smoke)) return (unchecked((int)0xFFB8B8B8), 0.24f);
        if (IsOption(options, ParticleTypes.Bubble)) return (unchecked((int)0xFF80C8FF), 0.12f);
        if (IsOption(options, ParticleTypes.SquidInk)) return (unchecked((int)0xFF202030), 0.2f);
        if (IsOption(options, ParticleTypes.GlowSquidInk)) return (unchecked((int)0xFF40F0D0), 0.22f);
        if (IsOption(options, ParticleTypes.Glow)) return (unchecked((int)0xFF80FFF0), 0.12f);
        var key = BuiltInRegistries.PARTICLE_TYPE.GetKey(options.Type);
        var path = key?.Path ?? string.Empty;
        if (path.Contains("flame", StringComparison.Ordinal) || path.Contains("fire", StringComparison.Ordinal)
            || path.Contains("lava", StringComparison.Ordinal))
            return (unchecked((int)0xFFFF8A20), 0.16f);
        if (path.Contains("portal", StringComparison.Ordinal) || path.Contains("end_rod", StringComparison.Ordinal))
            return (unchecked((int)0xFFB040FF), 0.18f);
        if (path.Contains("heart", StringComparison.Ordinal)) return (unchecked((int)0xFFFF3050), 0.18f);
        if (path.Contains("happy", StringComparison.Ordinal) || path.Contains("effect", StringComparison.Ordinal))
            return (unchecked((int)0xFF70FF80), 0.14f);
        if (path.Contains("soul", StringComparison.Ordinal)) return (unchecked((int)0xFF40D0FF), 0.15f);
        return (unchecked((int)0xFFFFFFFF), 0.12f);
    }

    //Tick advances every live particle by one client frame; deltaSeconds is kept for interpolation parity
    public void Tick(double deltaSeconds)
    {
        if (_disposed || _particles.Count == 0) return;
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Age++;
            if (p.Age >= p.Lifetime)
            {
                _particles.RemoveAt(i);
                continue;
            }
            p.VelocityY -= p.Gravity;
            p.X += p.VelocityX;
            p.Y += p.VelocityY;
            p.Z += p.VelocityZ;
            p.VelocityX *= 0.98;
            p.VelocityY *= 0.98;
            p.VelocityZ *= 0.98;
        }
    }

    //Render emits camera-facing billboard quads into the open world render pass, maps to the particle submission phase
    public void Render(RenderPass pass, Camera camera, GpuDevice device)
    {
        LastDrawCallCount = 0;
        if (_disposed || _particles.Count == 0) return;
        _buffers ??= new MultiBufferSource.BufferSource(device);
        _buffers.Discard();
        var consumer = _buffers.GetBuffer(RenderTypes.DebugQuads());
        var forward = camera.Forward;
        var right = Vector3.Cross(forward, Vector3.UnitY);
        right = right.LengthSquared() < 1e-5f ? Vector3.UnitX : Vector3.Normalize(right);
        var up = Vector3.Normalize(Vector3.Cross(right, forward));

        foreach (var p in _particles)
        {
            var life = 1f - (float)p.Age / p.Lifetime;
            var alpha = (int)(255f * Math.Clamp(life, 0f, 1f));
            var argb = (p.Color & 0x00FFFFFF) | (alpha << 24);
            var half = p.Size * 0.5f;
            var center = new Vector3((float)p.X, (float)p.Y, (float)p.Z);
            var rx = right * half;
            var uy = up * half;
            var p0 = center - rx - uy;
            var p1 = center + rx - uy;
            var p2 = center + rx + uy;
            var p3 = center - rx + uy;
            consumer.SetColor(argb);
            consumer.AddVertex(p0.X, p0.Y, p0.Z);
            consumer.SetColor(argb);
            consumer.AddVertex(p1.X, p1.Y, p1.Z);
            consumer.SetColor(argb);
            consumer.AddVertex(p2.X, p2.Y, p2.Z);
            consumer.SetColor(argb);
            consumer.AddVertex(p3.X, p3.Y, p3.Z);
        }
        _buffers.EndBatch(pass);
        LastDrawCallCount = _buffers.LastDrawCount;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _particles.Clear();
        _buffers?.Dispose();
        _buffers = null;
    }

    private sealed class ClientParticle
    {
        public ParticleOptions Options = null!;
        public double X, Y, Z;
        public double VelocityX, VelocityY, VelocityZ;
        public float Gravity;
        public int Color;
        public float Size;
        public int Age;
        public int Lifetime;
    }
}
