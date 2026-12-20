using System.Text;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen;
using NacreCraft.Game.World.Particle;
using NacreCraft.Game.World.Phys.Collision;
using NacreCraft.Logging;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Registry.State;
using NacreCraft.Storage;
using NacreCraft.Util;
using NacreCraft.Util.Random;

namespace NacreCraft.Game.Util;

//loading progress receiver, maps to vanilla net.minecraft.util.ProgressListener
//The component message is carried by the Network.Chat Component base type
public interface ProgressListener
{
    void ProgressStartNoAbort(Component title);
    void ProgressStart(Component title);
    void ProgressStage(Component stage);
    void ProgressStagePercentage(int progress);
    void Stop();
}

//diagnostic problem collection interface, maps to vanilla net.minecraft.util.ProblemReporter
//Simplified ResourceKey wildcards are represented as object; path formatting uses the key's ToString
public interface ProblemReporter
{
    public interface PathElement
    {
        string Get();
    }

    public interface Problem
    {
        string Description();
    }

    static readonly ProblemReporter Discarding = new DiscardingReporter();

    ProblemReporter ForChild(PathElement path);

    void Report(Problem problem);

    sealed class DiscardingReporter : ProblemReporter
    {
        public ProblemReporter ForChild(PathElement path) => this;
        public void Report(Problem problem) { }
    }

    public sealed record RootFieldPathElement(string Name) : PathElement
    {
        public string Get() => Name;
    }

    public sealed class RootElementPathElement(object id) : PathElement
    {
        public object Id { get; } = id;
        public string Get() => "{" + Id + "}";
    }

    public sealed record FieldPathElement(string Name) : PathElement
    {
        public string Get() => "." + Name;
    }

    public sealed record IndexedFieldPathElement(string Name, int Index) : PathElement
    {
        public string Get() => "." + Name + "[" + Index + "]";
    }

    public sealed record IndexedPathElement(int Index) : PathElement
    {
        public string Get() => "[" + Index + "]";
    }

    public sealed record MapEntryPathElement(string Name, string Key) : PathElement
    {
        public string Get() => "." + Name + "[" + Key + "]";
    }

    public sealed record ElementReferencePathElement(object Id) : PathElement
    {
        public string Get() => "->{" + Id + "}";
    }

    //Collector collects problems along a path tree, maps to vanilla ProblemReporter.Collector
    public class Collector : ProblemReporter
    {
        public static readonly PathElement EmptyRoot = new EmptyRootElement();

        private readonly Collector? _parent;
        private readonly PathElement _element;
        private readonly List<Entry> _problems = new();

        private sealed record Entry(Collector Source, Problem Problem)
        {
            public override string ToString() => Source._element.Get() + ": " + Problem.Description();
        }

        private sealed class EmptyRootElement : PathElement
        {
            public string Get() => string.Empty;
        }

        public Collector() : this(EmptyRoot) { }

        public Collector(PathElement root)
        {
            _parent = null;
            _element = root;
        }

        private Collector(Collector parent, PathElement path) : this(parent._problems)
        {
            _parent = parent;
            _element = path;
        }

        private Collector(List<Entry> problems)
        {
            _parent = null;
            _element = EmptyRoot;
            _problems = problems;
        }

        public ProblemReporter ForChild(PathElement path) => new Collector(this, path);

        public void Report(Problem problem) => _problems.Add(new Entry(this, problem));

        public bool IsEmpty() => _problems.Count == 0;

        public void ForEach(Action<string, Problem> output)
        {
            var elements = new List<PathElement>();
            var path = new StringBuilder();
            foreach (var entry in _problems)
            {
                Collector? current = entry.Source;
                while (current is not null)
                {
                    elements.Add(current._element);
                    current = current._parent;
                }
                for (var i = elements.Count - 1; i >= 0; i--) path.Append(elements[i].Get());
                output(path.ToString(), entry.Problem);
                path.Clear();
                elements.Clear();
            }
        }

        public string GetReport()
        {
            var grouped = new SortedDictionary<string, List<Problem>>(StringComparer.Ordinal);
            ForEach((path, problem) =>
            {
                if (!grouped.TryGetValue(path, out var list)) grouped[path] = list = new List<Problem>();
                list.Add(problem);
            });
            return string.Join(Crypt.MimeLineSeparator, grouped.Select(group =>
                " at " + group.Key + ": " + string.Join("; ", group.Value.Select(p => p.Description()))));
        }

        public string GetTreeReport()
        {
            var root = new ProblemTreeNode(_element);
            foreach (var entry in _problems)
            {
                var elements = new List<PathElement>();
                Collector? current = entry.Source;
                while (current is not null && !ReferenceEquals(current, this))
                {
                    elements.Add(current._element);
                    current = current._parent;
                }
                var node = root;
                for (var i = elements.Count - 1; i >= 0; i--) node = node.Child(elements[i]);
                node.Problems.Add(entry.Problem);
            }
            return string.Join(Crypt.MimeLineSeparator, root.GetLines());
        }

        private sealed class ProblemTreeNode(PathElement element)
        {
            private readonly PathElement _element = element;
            public List<Problem> Problems { get; } = new();
            private readonly Dictionary<PathElement, ProblemTreeNode> _children = new();

            public ProblemTreeNode Child(PathElement childElement)
            {
                if (!_children.TryGetValue(childElement, out var child))
                    _children[childElement] = child = new ProblemTreeNode(childElement);
                return child;
            }

            public List<string> GetLines()
            {
                var problemCount = Problems.Count;
                var childCount = _children.Count;
                if (problemCount == 0 && childCount == 0) return new List<string>();
                if (problemCount == 0 && childCount == 1)
                {
                    var lines = new List<string>();
                    foreach (var child in _children.Values) lines.AddRange(child.GetLines());
                    if (lines.Count > 0) lines[0] = _element.Get() + lines[0];
                    return lines;
                }
                if (problemCount == 1 && childCount == 0)
                    return new List<string> { _element.Get() + ": " + Problems[0].Description() };
                var result = new List<string>();
                foreach (var child in _children.Values) result.AddRange(child.GetLines());
                for (var i = 0; i < result.Count; i++) result[i] = "  " + result[i];
                foreach (var problem in Problems) result.Add("  " + problem.Description());
                result.Insert(0, _element.Get() + ":");
                return result;
            }
        }
    }

    //ScopedCollector logs collected problems when closed, maps to vanilla ScopedCollector
    public sealed class ScopedCollector : Collector, IDisposable
    {
        private readonly TextWriter? _writer;
        private readonly string _name;

        public ScopedCollector(TextWriter? writer = null, string name = "serialization") : base()
        {
            _writer = writer;
            _name = name;
        }

        public ScopedCollector(PathElement root, TextWriter? writer = null, string name = "serialization") : base(root)
        {
            _writer = writer;
            _name = name;
        }

        public void Close()
        {
            if (IsEmpty()) return;
            var report = "[" + _name + "] Serialization errors:\n" + GetTreeReport();
            if (_writer is not null) _writer.WriteLine(report);
            Log.Warning(report);
        }

        public void Dispose() => Close();
    }
}

//light coordinate packing and blending, maps to vanilla net.minecraft.util.LightCoordsUtil
//GetLightCoords does not have a separate emissiveRendering flag in NC's BlockState, so light emission > 0 marks a full-bright block
public static class LightCoordsUtil
{
    public const int FullBright = 15728880;
    public const int FullSky = 15728640;
    private const int MaxSmoothLightLevel = 240;

    public interface BrightnessGetter
    {
        public static readonly BrightnessGetter Default = new DefaultBrightnessGetter();

        int PackedBrightness(BlockAndLightGetter level, BlockPos pos);
    }

    private sealed class DefaultBrightnessGetter : BrightnessGetter
    {
        public int PackedBrightness(BlockAndLightGetter level, BlockPos pos)
        {
            var sky = level.GetBrightness(LightLayer.Sky, pos);
            var block = level.GetBrightness(LightLayer.Block, pos);
            return Pack(block, sky);
        }
    }

    public static int Pack(int block, int sky) => (block << 4) | (sky << 20);
    public static int Block(int packed) => (packed >> 4) & 15;
    public static int Sky(int packed) => (packed >> 20) & 15;

    //withBlock replaces the block light nibble while preserving the sky nibble and unrelated high bits
    public static int WithBlock(int coords, int block) => (coords & ~0xF0) | ((block & 15) << 4);

    public static int SmoothPack(int block, int sky) => (block & 255) | ((sky & 255) << 16);
    public static int SmoothBlock(int packed) => packed & 255;
    public static int SmoothSky(int packed) => (packed >> 16) & 255;

    public static int AddSmoothBlockEmission(int lightCoords, float blockLightEmission)
    {
        var emittedBlock = (int)(Mth.Clamp(Mth.Clamp(blockLightEmission, 0f, 1f), 0f, 1f) * 240f);
        var block = Math.Min(SmoothBlock(lightCoords) + emittedBlock, MaxSmoothLightLevel);
        return SmoothPack(block, SmoothSky(lightCoords));
    }

    public static int Max(int coords1, int coords2)
        => Pack(Math.Max(Block(coords1), Block(coords2)), Math.Max(Sky(coords1), Sky(coords2)));

    public static int LightCoordsWithEmission(int lightCoords, int emission)
    {
        if (emission == 0) return lightCoords;
        return Pack(Math.Max(Block(lightCoords), emission), Math.Max(Sky(lightCoords), emission));
    }

    public static int SmoothBlend(int neighbor1, int neighbor2, int neighbor3, int center)
    {
        if (Sky(center) > 2 || Block(center) > 2)
        {
            if (neighbor1 == 0) neighbor1 = center;
            else if (Sky(neighbor1) == 0) neighbor1 |= center & 0xFF0000;
            if (neighbor2 == 0) neighbor2 = center;
            else if (Sky(neighbor2) == 0) neighbor2 |= center & 0xFF0000;
            if (neighbor3 == 0) neighbor3 = center;
            else if (Sky(neighbor3) == 0) neighbor3 |= center & 0xFF0000;
        }
        return ((neighbor1 + neighbor2 + neighbor3 + center) >> 2) & 0x00FF00FF;
    }

    public static int SmoothWeightedBlend(int coords1, int coords2, int coords3, int coords4,
        float weight1, float weight2, float weight3, float weight4)
    {
        var sky = (int)(SmoothSky(coords1) * weight1 + SmoothSky(coords2) * weight2 + SmoothSky(coords3) * weight3 + SmoothSky(coords4) * weight4);
        var block = (int)(SmoothBlock(coords1) * weight1 + SmoothBlock(coords2) * weight2 + SmoothBlock(coords3) * weight3 + SmoothBlock(coords4) * weight4);
        return SmoothPack(block, sky);
    }

    public static int GetLightCoords(BlockAndLightGetter level, BlockPos pos)
        => GetLightCoords(BrightnessGetter.Default, level, level.GetBlockState(pos.X, pos.Y, pos.Z), pos);

    public static int GetLightCoords(BrightnessGetter brightnessGetter, BlockAndLightGetter level, BlockState state, BlockPos pos)
    {
        if (state.GetLightEmission() >= 15) return FullBright;
        var packedBrightness = brightnessGetter.PackedBrightness(level, pos);
        var block = Block(packedBrightness);
        var blockSelfEmission = state.GetLightEmission();
        if (block < blockSelfEmission) return WithBlock(packedBrightness, blockSelfEmission);
        return packedBrightness;
    }
}

//particle placement helpers, maps to vanilla net.minecraft.util.ParticleUtils
//Particle velocity is carried in the ServerLevel.SendParticles delta argument, so individual velocity is approximated
public static class ParticleUtils
{
    private static void Spawn(ServerLevel level, ParticleOptions particle, double x, double y, double z,
        double vx, double vy, double vz)
        => level.SendParticles(particle, new Vec3(x, y, z), new Vec3(vx, vy, vz), 1.0f, 1);

    public static void SpawnParticlesOnBlockFaces(ServerLevel level, BlockPos pos, ParticleOptions particle,
        NacreCraft.Game.World.Level.LevelGen.IntProvider particlesPerFaceRange)
    {
        var random = level.Random;
        foreach (var direction in Direction.Values)
            SpawnParticlesOnBlockFace(level, pos, particle, particlesPerFaceRange, direction,
                () => new Vec3(Mth.NextDouble(random, -0.5, 0.5), Mth.NextDouble(random, -0.5, 0.5), Mth.NextDouble(random, -0.5, 0.5)), 0.55);
    }

    public static void SpawnParticlesOnBlockFace(ServerLevel level, BlockPos pos, ParticleOptions particle,
        NacreCraft.Game.World.Level.LevelGen.IntProvider particlesPerFaceRange, Direction face, Func<Vec3> speedSupplier, double stepFactor)
    {
        var count = particlesPerFaceRange.Sample(level.Random);
        for (var i = 0; i < count; i++)
            SpawnParticleOnFace(level, pos, face, particle, speedSupplier(), stepFactor);
    }

    public static void SpawnParticlesAlongAxis(Direction.Axis axis, ServerLevel level, BlockPos pos, double radius,
        ParticleOptions particle, UniformInt sparkCount)
    {
        var center = Vec3.AtCenterOf(pos);
        var stepX = axis == Direction.Axis.X;
        var stepY = axis == Direction.Axis.Y;
        var stepZ = axis == Direction.Axis.Z;
        var random = level.Random;
        var count = sparkCount.Sample(random);
        for (var i = 0; i < count; i++)
        {
            var x = center.X + Mth.NextDouble(random, -1.0, 1.0) * (stepX ? 0.5 : radius);
            var y = center.Y + Mth.NextDouble(random, -1.0, 1.0) * (stepY ? 0.5 : radius);
            var z = center.Z + Mth.NextDouble(random, -1.0, 1.0) * (stepZ ? 0.5 : radius);
            Spawn(level, particle, x, y, z, stepX ? Mth.NextDouble(random, -1.0, 1.0) : 0.0,
                stepY ? Mth.NextDouble(random, -1.0, 1.0) : 0.0, stepZ ? Mth.NextDouble(random, -1.0, 1.0) : 0.0);
        }
    }

    public static void SpawnParticleOnFace(ServerLevel level, BlockPos pos, Direction face, ParticleOptions particle,
        Vec3 speed, double stepFactor)
    {
        var center = Vec3.AtCenterOf(pos);
        var stepX = face.StepX;
        var stepY = face.StepY;
        var stepZ = face.StepZ;
        var random = level.Random;
        var x = center.X + (stepX == 0 ? Mth.NextDouble(random, -0.5, 0.5) : stepX * stepFactor);
        var y = center.Y + (stepY == 0 ? Mth.NextDouble(random, -0.5, 0.5) : stepY * stepFactor);
        var z = center.Z + (stepZ == 0 ? Mth.NextDouble(random, -0.5, 0.5) : stepZ * stepFactor);
        Spawn(level, particle, x, y, z, stepX == 0 ? speed.X : 0.0, stepY == 0 ? speed.Y : 0.0, stepZ == 0 ? speed.Z : 0.0);
    }

    public static void SpawnParticleBelow(ServerLevel level, BlockPos pos, RandomSource random, ParticleOptions particle)
        => Spawn(level, particle, pos.X + random.NextDouble(), pos.Y - 0.05, pos.Z + random.NextDouble(), 0.0, 0.0, 0.0);

    public static void SpawnParticleInBlock(ServerLevel level, BlockPos pos, int count, ParticleOptions particle)
    {
        var state = level.GetBlockState(pos) ?? default;
        var spreadHeight = state.IsAir ? 1.0 : 1.0;
        SpawnParticles(level, pos, count, 0.5, spreadHeight, true, particle);
    }

    public static void SpawnParticles(ServerLevel level, BlockPos pos, int count, double spreadWidth,
        double spreadHeight, bool allowFloatingParticles, ParticleOptions particle)
    {
        var random = level.Random;
        for (var i = 0; i < count; i++)
        {
            var vx = random.NextGaussian() * 0.02;
            var vy = random.NextGaussian() * 0.02;
            var vz = random.NextGaussian() * 0.02;
            var spreadStartOffset = 0.5 - spreadWidth;
            var x = pos.X + spreadStartOffset + random.NextDouble() * spreadWidth * 2.0;
            var y = pos.Y + random.NextDouble() * spreadHeight;
            var z = pos.Z + spreadStartOffset + random.NextDouble() * spreadWidth * 2.0;
            if (!allowFloatingParticles)
            {
                var below = level.GetBlockState(new BlockPos(Mth.Floor(x), Mth.Floor(y - 1.0), Mth.Floor(z))) ?? default;
                if (!below.IsAir) continue;
                continue;
            }
            Spawn(level, particle, x, y, z, vx, vy, vz);
        }
    }

    public static void SpawnSmashAttackParticles(ServerLevel level, BlockPos pos, int count)
    {
        var center = Vec3.AtCenterOf(pos).Add(0.0, 0.5, 0.0);
        var state = level.GetBlockState(pos) ?? default;
        var pillarType = ParticleTypes.Find(Identifier.WithDefaultNamespace("dust_pillar")) as BlockParticleType;
        if (pillarType is null) return;
        var particle = new BlockParticleOption(pillarType, state);
        var random = level.Random;
        for (var i = 0; i < count / 3.0f; i++)
            Spawn(level, particle, center.X + random.NextGaussian() / 2.0, center.Y,
                center.Z + random.NextGaussian() / 2.0, random.NextGaussian() * 0.2, random.NextGaussian() * 0.2, random.NextGaussian() * 0.2);
        for (var i = 0; i < count / 1.5f; i++)
            Spawn(level, particle, center.X + 3.5 * Math.Cos(i) + random.NextGaussian() / 2.0, center.Y,
                center.Z + 3.5 * Math.Sin(i) + random.NextGaussian() / 2.0, random.NextGaussian() * 0.05, random.NextGaussian() * 0.05, random.NextGaussian() * 0.05);
    }
}

//mob spawn positioning helper, maps to vanilla net.minecraft.util.SpawnUtil
//The spawn AABB uses EntityType.Width/Height because NC's EntityType does not define getSpawnAABB
public static class SpawnUtil
{
    public delegate bool Strategy(ServerLevel level, BlockPos pos, BlockState blockState, BlockPos abovePos, BlockState aboveState);

    public static readonly Strategy LegacyIronGolem = (level, pos, blockState, abovePos, aboveState) =>
        !blockState.IsAir && (aboveState.IsAir || !aboveState.FluidState.IsEmpty);

    public static readonly Strategy OnTopOfCollider = (level, pos, blockState, abovePos, aboveState) =>
        aboveState.IsAir && !blockState.IsAir;

    public static readonly Strategy OnTopOfColliderNoLeaves = OnTopOfCollider;

    public static T? TrySpawnMob<T>(EntityType<T> entityType, EntitySpawnReason spawnReason, ServerLevel level,
        BlockPos start, int spawnAttempts, int spawnRangeXZ, int spawnRangeY, Strategy strategy, bool checkCollisions)
        where T : class
    {
        var random = level.Random;
        for (var i = 0; i < spawnAttempts; i++)
        {
            var dx = Mth.RandomBetweenInclusive(random, -spawnRangeXZ, spawnRangeXZ);
            var dz = Mth.RandomBetweenInclusive(random, -spawnRangeXZ, spawnRangeXZ);
            var searchPos = start.Offset(dx, spawnRangeY, dz);
            if (!level.WorldBorder.IsWithinBounds(searchPos)) continue;
            if (!MoveToPossibleSpawnPosition(level, spawnRangeY, searchPos, strategy, out var spawnPos)) continue;
            var aabb = new AABB(spawnPos.X + 0.5 - entityType.Width / 2.0, spawnPos.Y, spawnPos.Z + 0.5 - entityType.Width / 2.0,
                spawnPos.X + 0.5 + entityType.Width / 2.0, spawnPos.Y + entityType.Height, spawnPos.Z + 0.5 + entityType.Width / 2.0);
            if (checkCollisions)
            {
                CollisionGetter collision = new LevelCollisionGetter(level, level.MinBuildHeight >> 4,
                    Math.Max(1, (level.MaxBuildHeight - level.MinBuildHeight) >> 4));
                if (!collision.NoCollision(aabb)) continue;
            }
            var entity = entityType.Create(level);
            if (entity is not T typed || entity is not Mob mob)
            {
                entity?.Discard();
                continue;
            }
            mob.SetPos(spawnPos.X + 0.5, spawnPos.Y, spawnPos.Z + 0.5);
            if (mob is PathfinderMob pathfinder && !pathfinder.CheckSpawnRules(level, spawnReason))
            {
                mob.Discard();
                continue;
            }
            if (!level.AddEntity(mob))
            {
                mob.Discard();
                continue;
            }
            return typed;
        }
        return null;
    }

    private static bool MoveToPossibleSpawnPosition(ServerLevel level, int spawnRangeY, BlockPos start, Strategy strategy,
        out BlockPos result)
    {
        var pos = start;
        var abovePos = pos.Offset(0, 1, 0);
        var aboveState = level.GetBlockState(abovePos) ?? default;
        for (var y = spawnRangeY; y >= -spawnRangeY; y--)
        {
            pos = pos.Offset(0, -1, 0);
            abovePos = pos.Offset(0, 1, 0);
            var currentState = level.GetBlockState(pos) ?? default;
            if (strategy(level, pos, currentState, abovePos, aboveState))
            {
                result = pos.Offset(0, 1, 0);
                return true;
            }
            aboveState = currentState;
        }
        result = default;
        return false;
    }
}
