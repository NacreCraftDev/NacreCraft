using System;
using System.Collections.Generic;
using System.Linq;
using NacreCraft.Codec;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Logging;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using Action = System.Action;

namespace NacreCraft.Game.GameTest.Framework;

//GameTestTicker ticks active test infos once per server tick, maps to vanilla GameTestTicker
public sealed class GameTestTicker
{
    public static readonly GameTestTicker Singleton = new();

    private enum State { Idle, Running, Halting }

    private readonly List<GameTestInfo> _tests = new();
    private GameTestRunner? _runner;
    private State _state = State.Idle;

    public void Add(GameTestInfo testInfo) => _tests.Add(testInfo);

    public void SetRunner(GameTestRunner runner) => _runner = runner;

    public void Clear()
    {
        if (_state != State.Idle)
        {
            _state = State.Halting;
            return;
        }
        _tests.Clear();
    }

    public void Tick()
    {
        if (_runner is null) return;
        _state = State.Running;
        foreach (var info in _tests.ToList())
        {
            if (!_tests.Contains(info)) continue;
            info.Tick(_runner);
            if (!info.IsDone()) continue;
            _tests.Remove(info);
            _runner.OnTestFinished(info);
        }
        var previous = _state;
        _state = State.Idle;
        if (previous == State.Halting)
        {
            _tests.Clear();
            _state = State.Idle;
        }
    }
}

//GameTestRunner schedules batches, environments and spawning, maps to vanilla GameTestRunner
public sealed class GameTestRunner
{
    public const int DefaultTestsPerRow = 8;

    public interface GameTestBatcher
    {
        IEnumerable<GameTestBatch> Batch(IEnumerable<GameTestInfo> infos);
    }

    public interface StructureSpawner
    {
        Optional<GameTestInfo> SpawnStructure(GameTestInfo testInfo);
        void OnBatchStart(ServerLevel level) { }

        public static StructureSpawner InPlace => new InPlaceSpawner();
        public static StructureSpawner NotSet => new NotSetSpawner();
    }

    private sealed class InPlaceSpawner : StructureSpawner
    {
        public Optional<GameTestInfo> SpawnStructure(GameTestInfo testInfo)
        {
            testInfo.PrepareTestStructure();
            testInfo.PlaceStructure();
            testInfo.StartExecution(1);
            return Optional<GameTestInfo>.Of(testInfo);
        }
    }

    private sealed class NotSetSpawner : StructureSpawner
    {
        public Optional<GameTestInfo> SpawnStructure(GameTestInfo testInfo) => Optional<GameTestInfo>.Empty();
    }

    private readonly List<GameTestInfo> _allTestInfos;
    private readonly List<GameTestBatch> _batches;
    private readonly ServerLevel _level;
    private readonly GameTestTicker _ticker;
    private readonly StructureSpawner _existingSpawner;
    private readonly StructureSpawner _newSpawner;
    private readonly bool _haltOnError;
    private readonly bool _clearBetweenBatches;
    private readonly List<GameTestBatchListener> _batchListeners = new();
    private readonly List<GameTestInfo> _currentBatchInfos = new();

    private int _currentBatchIndex = -1;
    private TestEnvironmentDefinition<object>? _currentEnvironment;
    private object? _currentEnvironmentData;
    private bool _started;
    private bool _stopped;

    private GameTestRunner(GameTestBatcher batcher, IEnumerable<GameTestBatch> batches, ServerLevel level,
        GameTestTicker ticker, StructureSpawner existingSpawner, StructureSpawner newSpawner, bool haltOnError,
        bool clearBetweenBatches)
    {
        _batches = batches.ToList();
        _allTestInfos = _batches.SelectMany(b => b.GameTestInfos).ToList();
        _level = level;
        _ticker = ticker;
        _existingSpawner = existingSpawner;
        _newSpawner = newSpawner;
        _haltOnError = haltOnError;
        _clearBetweenBatches = clearBetweenBatches;
        foreach (var info in _allTestInfos)
            info.AddListener(new ReportGameListener());
        _ticker.SetRunner(this);
    }

    public IReadOnlyList<GameTestInfo> GetTestInfos() => _allTestInfos;

    public void AddListener(GameTestBatchListener listener) => _batchListeners.Add(listener);

    public void Start()
    {
        _started = true;
        _stopped = false;
        StartBatch(0);
    }

    public void Stop()
    {
        _stopped = true;
        _ticker.Clear();
        EndCurrentEnvironment();
    }

    private void StartBatch(int index)
    {
        if (_stopped) return;
        if (index >= _batches.Count)
        {
            EndCurrentEnvironment();
            return;
        }
        if (index > 0 && _clearBetweenBatches)
        {
            foreach (var old in _batches[index - 1].GameTestInfos)
            {
                try
                {
                    var be = old.GetTestInstanceBlockEntity();
                    StructureUtils.ClearSpaceForStructure(be.GetTestBoundingBox(), _level);
                }
                catch (Exception) { }
            }
        }
        _currentBatchIndex = index;
        var batch = _batches[index];
        _currentBatchInfos.Clear();
        _existingSpawner.OnBatchStart(_level);
        _newSpawner.OnBatchStart(_level);

        EndCurrentEnvironment();
        _currentEnvironment = batch.Environment ?? GameTestEnvironments.Default;
        _currentEnvironmentData = _currentEnvironment.Setup(_level);

        foreach (var listener in _batchListeners) listener.TestBatchStarting(batch);
        foreach (var info in batch.GameTestInfos)
        {
            var spawner = info.HasTestBlockPos ? _existingSpawner : _newSpawner;
            var spawned = spawner.SpawnStructure(info);
            if (!spawned.IsPresent) continue;
            _currentBatchInfos.Add(info);
            _ticker.Add(info);
        }
        if (_currentBatchInfos.Count == 0)
        {
            EndCurrentEnvironment();
            StartBatch(index + 1);
        }
    }

    private void EndCurrentEnvironment()
    {
        if (_currentEnvironment is null) return;
        _currentEnvironment.Teardown(_level, _currentEnvironmentData ?? new object());
        _currentEnvironment = null;
        _currentEnvironmentData = null;
    }

    public void OnTestFinished(GameTestInfo info)
    {
        if (_stopped) return;
        if (info.HasFailed() && _haltOnError)
        {
            Stop();
            return;
        }
        if (_currentBatchIndex < 0 || !_currentBatchInfos.Contains(info)) return;
        if (!_currentBatchInfos.All(t => t.IsDone())) return;
        var batch = _batches[_currentBatchIndex];
        EndCurrentEnvironment();
        foreach (var listener in _batchListeners) listener.TestBatchFinished(batch);
        if (_stopped) return;
        StartBatch(_currentBatchIndex + 1);
    }

    public void RerunTest(GameTestInfo info)
    {
        var copy = info.CopyReset();
        foreach (var listener in info.GetListeners()) listener.TestAddedForRerun(info, copy, this);
        var spawned = _existingSpawner.SpawnStructure(copy);
        if (!spawned.IsPresent) return;
        _allTestInfos.Add(copy);
        _currentBatchInfos.Add(copy);
        _ticker.Add(copy);
    }

    public sealed class Builder
    {
        private readonly Collection<GameTestBatch> _batches;
        private readonly ServerLevel _level;
        private GameTestBatcher _batcher = GameTestBatchFactory.FromGameTestInfo();
        private GameTestTicker _ticker = GameTestTicker.Singleton;
        private StructureSpawner _existingSpawner = StructureSpawner.InPlace;
        private StructureSpawner _newSpawner = StructureSpawner.NotSet;
        private bool _haltOnError;
        private bool _clearBetweenBatches;

        private sealed class Collection<T> : List<T>
        {
        }

        private Builder(IEnumerable<GameTestBatch> batches, ServerLevel level)
        {
            _batches = new Collection<GameTestBatch>();
            _batches.AddRange(batches);
            _level = level;
        }

        public static Builder FromBatches(IEnumerable<GameTestBatch> batches, ServerLevel level)
            => new(batches, level);

        public static Builder FromInfo(IEnumerable<GameTestInfo> tests, ServerLevel level)
            => new(GameTestBatchFactory.FromGameTestInfo().Batch(tests), level);

        public Builder Batcher(GameTestBatcher batcher) { _batcher = batcher; return this; }
        public Builder HaltOnError() { _haltOnError = true; return this; }
        public Builder ClearBetweenBatches() { _clearBetweenBatches = true; return this; }
        public Builder NewStructureSpawner(StructureSpawner spawner) { _newSpawner = spawner; return this; }
        public Builder ExistingStructureSpawner(StructureGridSpawner spawner) { _existingSpawner = spawner; return this; }
        public Builder ExistingStructureSpawner(StructureSpawner spawner) { _existingSpawner = spawner; return this; }
        public Builder Ticker(GameTestTicker ticker) { _ticker = ticker; return this; }

        public GameTestRunner Build()
            => new(_batcher, _batches, _level, _ticker, _existingSpawner, _newSpawner, _haltOnError, _clearBetweenBatches);
    }
}

//ReportGameListener reports test outcomes and retries, maps to vanilla ReportGameListener
public sealed class ReportGameListener : GameTestListener
{
    private int _attempts;
    private int _successes;

    public void TestStructureLoaded(GameTestInfo testInfo) => _attempts++;

    public void TestPassed(GameTestInfo testInfo, GameTestRunner runner)
    {
        _successes++;
        var text = $"{testInfo.Id()} passed! ({testInfo.GetRunTime()}ms / {testInfo.GetTick()} gameticks)";
        LogPassed(testInfo, text);
        GlobalTestReporter.OnTestSuccess(testInfo);
    }

    public void TestFailed(GameTestInfo testInfo, GameTestRunner runner)
    {
        FailedTestTracker.RememberFailedTest(testInfo.GetTest());
        var error = testInfo.GetError() ?? new GameTestTimeoutException(Component.Literal("Unknown test failure"));
        LogFailed(testInfo, error);
        GlobalTestReporter.OnTestFailed(testInfo);
    }

    public void TestAddedForRerun(GameTestInfo original, GameTestInfo copy, GameTestRunner runner)
        => copy.AddListener(this);

    public static void ReportPassed(GameTestInfo testInfo, string text)
    {
        try { testInfo.GetTestInstanceBlockEntity().SetSuccess(); } catch (Exception) { }
        LogPassed(testInfo, text);
        GlobalTestReporter.OnTestSuccess(testInfo);
    }

    public static void ReportFailure(GameTestInfo testInfo, Exception error)
    {
        try
        {
            var message = error is GameTestAssertException assertion ? assertion.GetDescription().GetString() : LogTestReporter.DescribeError(error);
            testInfo.GetTestInstanceBlockEntity().SetErrorMessage(message);
        }
        catch (Exception) { }
        LogFailed(testInfo, error);
        GlobalTestReporter.OnTestFailed(testInfo);
    }

    private static void LogPassed(GameTestInfo testInfo, string text)
        => Log.Info(text);

    private static void LogFailed(GameTestInfo testInfo, Exception error)
    {
        var message = error is GameTestAssertException assertion
            ? assertion.GetDescription().GetString()
            : LogTestReporter.DescribeError(error);
        if (testInfo.IsRequired()) Log.Error($"Test {testInfo.Id()} failed: {message}");
        else Log.Warning($"(optional) Test {testInfo.Id()} failed: {message}");
    }
}

//StructureUtils test structure bounds and lookup helpers, maps to vanilla StructureUtils
public static class StructureUtils
{
    public const int DefaultYSearchRadius = 10;

    public static Rotation GetRotationForRotationSteps(int steps)
    {
        var normalized = ((steps % 4) + 4) % 4;
        return normalized switch
        {
            1 => Rotation.Clockwise90,
            2 => Rotation.Clockwise180,
            3 => Rotation.Counterclockwise90,
            _ => Rotation.None,
        };
    }

    public static int GetRotationStepsForRotation(Rotation rotation) => rotation switch
    {
        Rotation.Clockwise90 => 1,
        Rotation.Clockwise180 => 2,
        Rotation.Counterclockwise90 => 3,
        _ => 0,
    };

    public static TestInstanceBlockEntity CreateNewEmptyTest(Identifier id, BlockPos structurePos, Vec3i size, Rotation rotation, ServerLevel level)
    {
        var entity = TestInstanceBlockEntity.GetOrCreate(level, structurePos);
        entity.TestId = id;
        entity.Size = size;
        entity.Rotation = rotation;
        entity.CurrentStatus = TestInstanceBlockEntity.Status.Cleared;
        var block = BuiltInRegistries.BLOCK.GetValue(Identifier.WithDefaultNamespace("test_instance_block")) as World.Level.Block.BlockBehaviour;
        if (block is not null) level.SetBlock(structurePos, block.DefaultBlockState, 3);
        return entity;
    }

    public static void ClearSpaceForStructure(AABB box, ServerLevel level)
    {
        var min = new BlockPos((int)Math.Floor(box.Min.X), (int)Math.Floor(box.Min.Y), (int)Math.Floor(box.Min.Z));
        var max = new BlockPos((int)Math.Ceiling(box.Max.X) - 1, (int)Math.Ceiling(box.Max.Y) - 1, (int)Math.Ceiling(box.Max.Z) - 1);
        var groundHeight = min.Y - 1;
        for (var x = min.X; x <= max.X; x++)
        for (var y = min.Y; y <= max.Y; y++)
        for (var z = min.Z; z <= max.Z; z++)
        {
            var pos = new BlockPos(x, y, z);
            level.SetBlock(pos, y < groundHeight ? World.Level.Block.Blocks.STONE.DefaultBlockState : World.Level.Block.Blocks.AIR.DefaultBlockState, 818);
        }
        foreach (var entity in level.GetEntitiesOfClass<Entity>(box, e => e is not World.Entity.Player && !e.IsRemoved).ToList())
            entity.Discard();
    }

    public static BlockPos GetTransformedFarCorner(BlockPos structurePosition, Vec3i size, Rotation rotation)
    {
        var far = StructureTemplate.Transform(new BlockPos(size.X - 1, size.Y - 1, size.Z - 1), Mirror.None, rotation, BlockPos.Zero);
        return structurePosition.Offset(new Vec3i(far.X, far.Y, far.Z));
    }

    public static AABB GetStructureBoundingBox(BlockPos northWestCorner, Vec3i size, Rotation rotation)
    {
        var far = GetTransformedFarCorner(northWestCorner, size, rotation);
        var minX = Math.Min(northWestCorner.X, far.X);
        var minY = Math.Min(northWestCorner.Y, far.Y);
        var minZ = Math.Min(northWestCorner.Z, far.Z);
        var maxX = Math.Max(northWestCorner.X, far.X) + 1;
        var maxY = Math.Max(northWestCorner.Y, far.Y) + 1;
        var maxZ = Math.Max(northWestCorner.Z, far.Z) + 1;
        return new AABB(minX, minY, minZ, maxX, maxY, maxZ);
    }

    public static Optional<BlockPos> FindTestContainingPos(BlockPos pos, int searchRadius, ServerLevel level)
    {
        foreach (var entity in TestInstanceBlockEntity.All(level))
        {
            if (!entity.GetStructureBoundingBox().Contains(new Vec3(pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5))) continue;
            if (IsCloserThan(entity.Pos, pos, searchRadius)) return Optional<BlockPos>.Of(entity.Pos);
        }
        return Optional<BlockPos>.Empty();
    }

    public static Optional<BlockPos> FindNearestTest(BlockPos relativeToPos, int searchRadius, ServerLevel level)
    {
        var candidates = TestInstanceBlockEntity.All(level)
            .Where(e => IsCloserThan(e.Pos, relativeToPos, searchRadius))
            .OrderBy(e => DistSqr(e.Pos, relativeToPos))
            .Select(e => e.Pos)
            .ToList();
        return candidates.Count > 0 ? Optional<BlockPos>.Of(candidates[0]) : Optional<BlockPos>.Empty();
    }

    public static IEnumerable<BlockPos> FindTestBlocks(BlockPos centerPos, int searchRadius, ServerLevel level)
        => TestInstanceBlockEntity.All(level)
            .Where(e => IsCloserThan(e.Pos, centerPos, searchRadius))
            .Select(e => e.Pos)
            .ToList();

    private static bool IsCloserThan(BlockPos a, BlockPos b, double distance)
        => DistSqr(a, b) < distance * distance;

    private static long DistSqr(BlockPos a, BlockPos b)
    {
        long dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z;
        return dx * dx + dy * dy + dz * dz;
    }

    public static IEnumerable<BlockPos> LookedAtTestPos(BlockPos pos, NacreCraft.Registry.Entity? camera, ServerLevel level)
    {
        if (camera is null) return Array.Empty<BlockPos>();
        return FindTestBlocks(pos, 250, level).Take(1);
    }
}

//StructureGridSpawner lays out structures in a grid, maps to vanilla StructureGridSpawner
public sealed class StructureGridSpawner : GameTestRunner.StructureSpawner
{
    private const int SpaceBetweenColumns = 5;
    private const int SpaceBetweenRows = 6;

    private readonly int _testsPerRow;
    private readonly bool _clearOnBatch;
    private readonly List<GameTestInfo> _testInLastBatch = new();
    private BlockPos _nextCorner;
    private readonly BlockPos _firstCorner;
    private int _testsInRow;
    private AABB _rowBounds;

    public StructureGridSpawner(BlockPos firstTestNorthWestCorner, int testsPerRow, bool clearOnBatch)
    {
        _firstCorner = firstTestNorthWestCorner;
        _nextCorner = firstTestNorthWestCorner;
        _testsPerRow = Math.Max(1, testsPerRow);
        _clearOnBatch = clearOnBatch;
        _rowBounds = new AABB(firstTestNorthWestCorner.X, firstTestNorthWestCorner.Y, firstTestNorthWestCorner.Z, 0, 0, 0);
    }

    public void OnBatchStart(ServerLevel level)
    {
        if (!_clearOnBatch) return;
        foreach (var info in _testInLastBatch)
        {
            try { StructureUtils.ClearSpaceForStructure(info.GetTestInstanceBlockEntity().GetTestBoundingBox(), level); }
            catch (Exception) { }
        }
        _testInLastBatch.Clear();
        _testsInRow = 0;
        _nextCorner = _firstCorner;
        _rowBounds = new AABB(_firstCorner.X, _firstCorner.Y, _firstCorner.Z, 0, 0, 0);
    }

    public Optional<GameTestInfo> SpawnStructure(GameTestInfo testInfo)
    {
        var corner = _nextCorner;
        testInfo.SetTestBlockPos(corner);
        testInfo.PrepareTestStructure();
        testInfo.PlaceStructure();
        if (testInfo.HasFailed()) return Optional<GameTestInfo>.Empty();
        testInfo.StartExecution(1);
        AABB bounds;
        try { bounds = testInfo.GetTestInstanceBlockEntity().GetTestBoundingBox(); }
        catch (Exception) { bounds = new AABB(corner.X, corner.Y, corner.Z, corner.X + 1, corner.Y + 1, corner.Z + 1); }
        var xSize = Math.Max(1, (int)Math.Ceiling(bounds.Max.X - bounds.Min.X));
        var zSize = Math.Max(1, (int)Math.Ceiling(bounds.Max.Z - bounds.Min.Z));
        _rowBounds = Union(_rowBounds, bounds);
        _nextCorner = _nextCorner.Offset(xSize + SpaceBetweenColumns, 0, 0);
        _testsInRow++;
        if (_testsInRow >= _testsPerRow)
        {
            _testsInRow = 0;
            var rowZ = Math.Max(1, (int)Math.Ceiling(_rowBounds.Max.Z - _rowBounds.Min.Z));
            _nextCorner = new BlockPos(_firstCorner.X, _firstCorner.Y, _nextCorner.Z + rowZ + SpaceBetweenRows);
            _rowBounds = new AABB(_nextCorner.X, _nextCorner.Y, _nextCorner.Z, _nextCorner.X, _nextCorner.Y, _nextCorner.Z);
        }
        _testInLastBatch.Add(testInfo);
        return Optional<GameTestInfo>.Of(testInfo);
    }

    private static AABB Union(AABB a, AABB b)
    {
        if (a.Min == Vec3.Zero && a.Max == Vec3.Zero) return b;
        return new AABB(
            Math.Min(a.Min.X, b.Min.X), Math.Min(a.Min.Y, b.Min.Y), Math.Min(a.Min.Z, b.Min.Z),
            Math.Max(a.Max.X, b.Max.X), Math.Max(a.Max.Y, b.Max.Y), Math.Max(a.Max.Z, b.Max.Z));
    }
}

//TestInstanceFinder functional instance provider, maps to vanilla TestInstanceFinder
public interface TestInstanceFinder
{
    IEnumerable<GameTestInstance> FindTests();
}

//TestPosFinder functional position provider, maps to vanilla TestPosFinder
public interface TestPosFinder
{
    IEnumerable<BlockPos> FindTestPos();
}

//TestFinder selects tests or test positions by radius/failure/selection, maps to vanilla TestFinder
public sealed class TestFinder : TestInstanceFinder, TestPosFinder
{
    private readonly IEnumerable<GameTestInstance> _tests;
    private readonly IEnumerable<BlockPos> _positions;
    private readonly NacreCraft.Game.Commands.ServerCommandSource? _source;

    private TestFinder(IEnumerable<GameTestInstance> tests, IEnumerable<BlockPos> positions,
        NacreCraft.Game.Commands.ServerCommandSource? source)
    {
        _tests = tests;
        _positions = positions;
        _source = source;
    }

    public IEnumerable<GameTestInstance> FindTests() => _tests;
    public IEnumerable<BlockPos> FindTestPos() => _positions;
    public NacreCraft.Game.Commands.ServerCommandSource? Source() => _source;
    public static Builder CreateBuilder() => new();

    public sealed class Builder
    {
        private Func<IEnumerable<GameTestInstance>> _tests = () => Array.Empty<GameTestInstance>();
        private Func<IEnumerable<BlockPos>> _positions = () => Array.Empty<BlockPos>();
        private NacreCraft.Game.Commands.ServerCommandSource? _source;
        private int _copies = 1;

        public Builder CreateMultipleCopies(int amount) { _copies = Math.Max(1, amount); return this; }

        public TestFinder Radius(NacreCraft.Game.Commands.ServerCommandSource source, int radius)
        {
            _source = source;
            var level = source.Level;
            if (level is not null)
            {
                var origin = new BlockPos((int)Math.Floor(source.Position.X), (int)Math.Floor(source.Position.Y), (int)Math.Floor(source.Position.Z));
                _positions = () => StructureUtils.FindTestBlocks(origin, radius, level);
            }
            _tests = () => Array.Empty<GameTestInstance>();
            return Build();
        }

        public TestFinder Nearest(NacreCraft.Game.Commands.ServerCommandSource source)
        {
            _source = source;
            var level = source.Level;
            if (level is not null)
            {
                var origin = new BlockPos((int)Math.Floor(source.Position.X), (int)Math.Floor(source.Position.Y), (int)Math.Floor(source.Position.Z));
                _positions = () => StructureUtils.FindNearestTest(origin, 15, level).Stream();
            }
            _tests = () => Array.Empty<GameTestInstance>();
            return Build();
        }

        public TestFinder AllNearby(NacreCraft.Game.Commands.ServerCommandSource source)
        {
            _source = source;
            var level = source.Level;
            if (level is not null)
            {
                var origin = new BlockPos((int)Math.Floor(source.Position.X), (int)Math.Floor(source.Position.Y), (int)Math.Floor(source.Position.Z));
                _positions = () => StructureUtils.FindTestBlocks(origin, 250, level);
            }
            _tests = () => Array.Empty<GameTestInstance>();
            return Build();
        }

        public TestFinder LookedAt(NacreCraft.Game.Commands.ServerCommandSource source)
        {
            _source = source;
            _positions = () => Array.Empty<BlockPos>();
            _tests = () => Array.Empty<GameTestInstance>();
            return Build();
        }

        public TestFinder FailedTests(NacreCraft.Game.Commands.ServerCommandSource source, bool onlyRequiredTests = false)
        {
            _source = source;
            _tests = () => FailedTestTracker.GetLastFailedTests().Where(t => !onlyRequiredTests || t.Required());
            _positions = () => Array.Empty<BlockPos>();
            return Build();
        }

        public TestFinder ByResourceSelection(NacreCraft.Game.Commands.ServerCommandSource source, IEnumerable<GameTestInstance> tests)
        {
            _source = source;
            _tests = () => tests;
            _positions = () => Array.Empty<BlockPos>();
            return Build();
        }

        private TestFinder Build()
        {
            var tests = _tests;
            var positions = _positions;
            if (_copies > 1)
            {
                tests = () => Repeat(tests(), _copies);
                positions = () => Repeat(positions(), _copies);
            }
            return new TestFinder(tests(), positions(), _source);
        }

        private static IEnumerable<T> Repeat<T>(IEnumerable<T> source, int copies)
        {
            var list = source.ToList();
            for (var i = 0; i < copies; i++)
                foreach (var item in list) yield return item;
        }
    }
}

//GameTestEntityBuilder entity spawn builder, maps to vanilla GameTestEntityBuilder
public class GameTestEntityBuilder<E> where E : Entity
{
    protected readonly GameTestHelper Helper;
    private readonly EntityType<object> _entityType;
    private readonly Vec3 _position;
    private EntitySpawnReason? _spawnReason;
    private Rotation? _rotation;
    private bool _requirePersistence = true;

    public GameTestEntityBuilder(GameTestHelper testHelper, EntityType<object> entityType, Vec3 position)
    {
        Helper = testHelper;
        _entityType = entityType;
        _position = position;
    }
    public GameTestEntityBuilder<E> SpawnReason(EntitySpawnReason spawnReason) { _spawnReason = spawnReason; return this; }
    public GameTestEntityBuilder<E> Rotation(Rotation rotation) { _rotation = rotation; return this; }
    public GameTestEntityBuilder<E> RequirePersistence(bool requirePersistence) { _requirePersistence = requirePersistence; return this; }

    public virtual E Spawn()
    {
        var created = _entityType.Create(Helper.GetLevel()) as E
            ?? throw Helper.AssertionException(BlockPos.Zero, "test.error.spawn_failure", _entityType.Id);
        if (_requirePersistence && created is Mob mob) mob.SetPersistenceRequired();
        created.SetPos(Helper.AbsoluteVector(_position), _rotation is { } r ? (float)r * 90f : 0f, 0f);
        if (_spawnReason is { } reason && created is Mob spawnMob)
            spawnMob.FinalizeSpawn(Helper.GetLevel(), reason, null);
        Helper.GetLevel().AddEntity(created);
        return created;
    }

    public List<E> Spawn(int amount)
    {
        var result = new List<E>();
        for (var i = 0; i < amount; i++) result.Add(Spawn());
        return result;
    }
}

//GameTestMobBuilder mob builder adding free-will control, maps to vanilla GameTestMobBuilder
public sealed class GameTestMobBuilder<E> : GameTestEntityBuilder<E> where E : Mob
{
    private bool _freeWill = true;

    public GameTestMobBuilder(GameTestHelper testHelper, EntityType<object> entityType, Vec3 position)
        : base(testHelper, entityType, position) { }

    public GameTestMobBuilder<E> WithNoFreeWill() { _freeWill = false; return this; }

    public override E Spawn()
    {
        var mob = base.Spawn();
        if (!_freeWill) mob.NoAi = true;
        return mob;
    }
}
