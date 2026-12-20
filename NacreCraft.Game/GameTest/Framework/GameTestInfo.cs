using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NacreCraft.Game.World.Entity;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;
using Action = System.Action;

namespace NacreCraft.Game.GameTest.Framework;

//GameTestInfo runtime state of one test execution, maps to vanilla net.minecraft.gametest.framework.GameTestInfo
public sealed class GameTestInfo
{
    private readonly GameTestInstance _test;
    private readonly Rotation _extraRotation;
    private readonly ServerLevel _level;
    private readonly RetryOptions _retryOptions;
    private readonly Stopwatch _timer = new();
    private readonly List<GameTestListener> _listeners = new();
    private readonly List<GameTestSequence> _sequences = new();
    private readonly Dictionary<long, Action> _runAtTickTime = new();

    private BlockPos? _testBlockPos;
    private bool _placedStructure;
    private bool _chunksLoaded;
    private bool _started;
    private bool _done;
    private bool _notified;
    private int _tickCount;
    private GameTestException? _error;
    private Identifier _id;

    public bool HasTestBlockPos => _testBlockPos.HasValue;
    public BlockPos? TestBlockPos => _testBlockPos;

    public GameTestInfo(GameTestInstance test, Rotation extraRotation, ServerLevel level, RetryOptions retryOptions)
    {
        _test = test;
        _extraRotation = extraRotation;
        _level = level;
        _retryOptions = retryOptions;
        _id = test.Structure();
    }

    public GameTestInfo SetTestBlockPos(BlockPos pos)
    {
        _testBlockPos = pos;
        return this;
    }

    public void SetId(Identifier id) => _id = id;

    public Identifier Id() => _id;
    public Identifier GetStructure() => _test.Structure();
    public BlockPos GetTestBlockPos() => _testBlockPos ?? throw new InvalidOperationException("Test block position not set");
    public BlockPos GetTestOrigin() => GetTestInstanceBlockEntity().GetStartCorner();
    public AABB GetStructureBounds() => GetTestInstanceBlockEntity().GetStructureBounds();
    public ServerLevel GetLevel() => _level;
    public GameTestInstance GetTest() => _test;
    public Rotation GetRotation() => AddRotation(_test.Rotation(), _extraRotation);
    public int GetTimeoutTicks() => Math.Max(1, _test.MaxTicks());
    public RetryOptions RetryOptions() => _retryOptions;
    public bool IsFlaky() => MaxAttempts() > 1;
    public int MaxAttempts() => _test.MaxAttempts();
    public int RequiredSuccesses() => _test.RequiredSuccesses();
    public bool IsRequired() => _test.Required();
    public bool IsOptional() => !_test.Required();
    public int GetTick() => _tickCount;
    public long GetRunTime() => _timer.ElapsedMilliseconds;
    public IEnumerable<GameTestListener> GetListeners() => _listeners;
    public GameTestException? GetError() => _error;
    public bool HasStarted() => _started;
    public bool HasSucceeded() => _done && _error is null;
    public bool HasFailed() => _error is not null;
    public bool IsDone() => _done;

    public GameTestInstanceBlockAccess GetInstanceBlockAccess() => throw new NotSupportedException();

    public TestInstanceBlockEntity GetTestInstanceBlockEntity()
    {
        var pos = GetTestBlockPos();
        return TestInstanceBlockEntity.Get(_level, pos)
            ?? throw new InvalidOperationException($"Test instance block entity missing at {pos}");
    }

    public GameTestInfo StartExecution(int tickDelay)
    {
        _tickCount = -(_test.SetupTicks() + tickDelay + 1);
        return this;
    }

    public GameTestInfo PrepareTestStructure()
    {
        if (_testBlockPos is null) throw new InvalidOperationException("Test block position must be set before preparing structure");
        var entity = TestInstanceBlockEntity.GetOrCreate(_level, _testBlockPos.Value);
        entity.TestId = _test.Structure();
        var template = TestStructureTemplates.Get(_test.Structure());
        entity.Size = template?.Size ?? new Vec3i(1, 1, 1);
        entity.Rotation = GetRotation();
        entity.Padding = _test.Padding();
        entity.SkyAccess = _test.SkyAccess();
        entity.IgnoreEntities = false;
        return this;
    }

    public void PlaceStructure()
    {
        if (_placedStructure) return;
        if (_testBlockPos is null)
        {
            Fail(Component.Literal("test.error.structure.failure"));
            return;
        }
        var entity = GetTestInstanceBlockEntity();
        if (!entity.PlaceStructure())
        {
            Fail(Component.Literal("test.error.structure.failure"));
            return;
        }
        _placedStructure = true;
        foreach (var listener in _listeners.ToList()) listener.TestStructureLoaded(this);
    }

    public void SetRunAtTickTime(long time, Action assertAtTickTime) => _runAtTickTime[time] = assertAtTickTime;

    public GameTestSequence CreateSequence()
    {
        var sequence = new GameTestSequence(this);
        _sequences.Add(sequence);
        return sequence;
    }

    public void Succeed()
    {
        if (_error is not null || _done) return;
        Finish();
    }

    public void Fail(Component message) => Fail(new GameTestAssertException(message, _tickCount));

    public void Fail(GameTestException exception)
    {
        if (_error is not null) return;
        _error = exception;
        Finish();
    }

    public void Tick(GameTestRunner runner)
    {
        if (_done)
        {
            NotifyIfDone(runner);
            return;
        }
        if (!_placedStructure)
        {
            PlaceStructure();
            if (_error is not null)
            {
                NotifyIfDone(runner);
                return;
            }
        }
        if (_error is not null)
        {
            Finish();
            NotifyIfDone(runner);
            return;
        }

        _tickCount++;
        if (_tickCount < 0) return;

        if (!_started)
        {
            _started = true;
            _timer.Start();
            try
            {
                _test.Run(new GameTestHelper(this));
            }
            catch (GameTestException e)
            {
                Fail(e);
            }
            catch (Exception e)
            {
                Fail(new UnknownGameTestException(e));
            }
        }

        if (_error is null)
        {
            foreach (var time in _runAtTickTime.Keys.Where(t => t <= _tickCount).OrderBy(t => t).ToList())
            {
                var action = _runAtTickTime[time];
                _runAtTickTime.Remove(time);
                try
                {
                    action();
                }
                catch (GameTestException e)
                {
                    Fail(e);
                    break;
                }
                catch (Exception e)
                {
                    Fail(new UnknownGameTestException(e));
                    break;
                }
                if (_error is not null) break;
            }
        }

        if (_error is null)
        {
            foreach (var sequence in _sequences.ToList())
            {
                sequence.TickAndContinue(_tickCount);
                if (_error is not null) break;
            }
        }

        if (_error is null && _tickCount > GetTimeoutTicks())
        {
            if (_sequences.Count == 0)
            {
                Fail(new GameTestTimeoutException(Component.Translatable("test.error.timeout.no_result")));
            }
            else
            {
                foreach (var sequence in _sequences.ToList()) sequence.TickAndFailIfNotComplete(_tickCount);
                if (_error is null)
                    Fail(new GameTestTimeoutException(Component.Translatable("test.error.timeout.no_sequences_finished")));
            }
        }

        if (_done) NotifyIfDone(runner);
    }

    private void Finish()
    {
        if (_done) return;
        _done = true;
        _timer.Stop();
    }

    private void NotifyIfDone(GameTestRunner runner)
    {
        if (!_done || _notified) return;
        _notified = true;
        foreach (var listener in _listeners.ToList())
        {
            if (_error is not null) listener.TestFailed(this, runner);
            else listener.TestPassed(this, runner);
        }
        if (_error is null)
        {
            foreach (var entity in _level.GetEntitiesOfClass<Entity>(GetStructureBounds().Inflate(1, 1, 1), e => e is not Player && !e.IsRemoved).ToList())
                entity.Discard();
        }
    }

    public void AddListener(GameTestListener listener) => _listeners.Add(listener);

    public GameTestInfo CopyReset()
    {
        var copy = new GameTestInfo(_test, _extraRotation, _level, _retryOptions).SetTestBlockPos(GetTestBlockPos());
        copy.SetId(_id);
        return copy;
    }

    private static Rotation AddRotation(Rotation first, Rotation second)
    {
        static int Steps(Rotation r) => r switch
        {
            Rotation.Clockwise90 => 1,
            Rotation.Clockwise180 => 2,
            Rotation.Counterclockwise90 => 3,
            _ => 0,
        };
        return ((Steps(first) + Steps(second)) % 4) switch
        {
            1 => Rotation.Clockwise90,
            2 => Rotation.Clockwise180,
            3 => Rotation.Counterclockwise90,
            _ => Rotation.None,
        };
    }

    public override string ToString() => $"{Id()}@{GetTestBlockPos()}";
}

//Marker used only to keep a distinct public nested accessor name; not exposed
public sealed class GameTestInstanceBlockAccess { }

//GameTestSequence ordered delayed assertions, maps to vanilla net.minecraft.gametest.framework.GameTestSequence
public sealed class GameTestSequence
{
    private sealed class Entry
    {
        public long Tick;
        public Action? Action;
        public Func<GameTestException>? FailFactory;
        public bool WaitUntil;
        public bool Completed;
    }

    private readonly GameTestInfo _parent;
    private readonly List<Entry> _entries = new();
    private long _lastScheduledTick;
    private bool _completed;

    public GameTestSequence(GameTestInfo parent) => _parent = parent;

    public GameTestSequence ThenWaitUntil(Action assertion)
    {
        Add(new Entry { WaitUntil = true, Action = assertion }, 1);
        return this;
    }

    public GameTestSequence ThenWaitUntil(long expectedDelay, Action assertion)
    {
        Add(new Entry { WaitUntil = true, Action = assertion }, expectedDelay);
        return this;
    }

    public GameTestSequence ThenWaitAtLeast(long minimumDelay, Action assertion)
    {
        Add(new Entry { WaitUntil = true, Action = assertion }, minimumDelay);
        return this;
    }

    public GameTestSequence ThenIdle(int ticks)
    {
        Add(new Entry(), ticks);
        return this;
    }

    public GameTestSequence ThenExecute(Action action)
    {
        Add(new Entry { Action = action }, 1);
        return this;
    }

    public GameTestSequence ThenExecuteAfter(int ticks, Action action)
    {
        Add(new Entry { Action = action }, Math.Max(1, ticks));
        return this;
    }

    public GameTestSequence ThenExecuteFor(int ticks, Action action)
    {
        for (var i = 0; i < ticks; i++) ThenExecute(action);
        return this;
    }

    public GameTestSequence ThenSucceed()
    {
        Add(new Entry { Action = () => _parent.Succeed() }, 1);
        return this;
    }

    public GameTestSequence ThenFail(Func<GameTestException> exceptionSupplier)
    {
        Add(new Entry { FailFactory = exceptionSupplier }, 1);
        return this;
    }

    public Condition ThenTrigger()
    {
        var entry = new Entry { Completed = true };
        Add(entry, 1);
        return new Condition(this, _parent);
    }

    private void Add(Entry entry, long delay)
    {
        var baseTick = Math.Max(_lastScheduledTick, _parent.GetTick());
        entry.Tick = baseTick + Math.Max(1, delay);
        _lastScheduledTick = entry.Tick;
        _entries.Add(entry);
    }

    public void TickAndContinue(int tick)
    {
        if (_completed) return;
        foreach (var entry in _entries)
        {
            if (entry.Completed || entry.Tick > tick) continue;
            RunEntry(entry, tick, failOnWaitFailure: false);
            if (_parent.HasFailed()) return;
        }
        if (_entries.All(e => e.Completed)) _completed = true;
    }

    public void TickAndFailIfNotComplete(int tick)
    {
        if (_completed) return;
        TickAndContinue(tick);
        if (_completed || _parent.HasFailed()) return;
        var pending = _entries.FirstOrDefault(e => !e.Completed);
        if (pending?.WaitUntil == true)
        {
            try
            {
                pending.Action?.Invoke();
                pending.Completed = true;
            }
            catch (Exception)
            {
                //Still not complete at timeout
            }
        }
    }

    private void RunEntry(Entry entry, int tick, bool failOnWaitFailure)
    {
        try
        {
            if (entry.FailFactory is not null)
            {
                _parent.Fail(entry.FailFactory());
                entry.Completed = true;
                return;
            }
            entry.Action?.Invoke();
            entry.Completed = true;
        }
        catch (GameTestException e)
        {
            if (entry.WaitUntil)
            {
                if (failOnWaitFailure) _parent.Fail(e);
                return;
            }
            _parent.Fail(e);
            entry.Completed = true;
        }
        catch (Exception e)
        {
            if (entry.WaitUntil)
            {
                if (failOnWaitFailure) _parent.Fail(new UnknownGameTestException(e));
                return;
            }
            _parent.Fail(new UnknownGameTestException(e));
            entry.Completed = true;
        }
    }

    public sealed class Condition
    {
        private readonly GameTestSequence _sequence;
        private readonly GameTestInfo _parent;
        private bool _triggered;

        internal Condition(GameTestSequence sequence, GameTestInfo parent)
        {
            _sequence = sequence;
            _parent = parent;
        }

        public void Trigger(int tick)
        {
            if (_triggered) return;
            _triggered = true;
            _sequence._lastScheduledTick = Math.Max(_sequence._lastScheduledTick, tick);
        }

        public void AssertTriggeredThisTick()
        {
            if (!_triggered) throw new InvalidOperationException("Condition not triggered");
        }
    }
}

//GameTestBatch a group of tests sharing one environment, maps to vanilla GameTestBatch
public sealed class GameTestBatch
{
    public int Index { get; }
    public IReadOnlyList<GameTestInfo> GameTestInfos { get; }
    public TestEnvironmentDefinition<object> Environment { get; }

    public GameTestBatch(int index, IEnumerable<GameTestInfo> gameTestInfos, TestEnvironmentDefinition<object> environment)
    {
        var list = gameTestInfos.ToList();
        if (list.Count == 0) throw new ArgumentException("A GameTestBatch must include at least one GameTestInfo!", nameof(gameTestInfos));
        Index = index;
        GameTestInfos = list;
        Environment = environment;
    }
}

//GameTestBatchFactory groups decorated tests into environment batches, maps to vanilla GameTestBatchFactory
public static class GameTestBatchFactory
{
    public delegate IEnumerable<GameTestInfo> TestDecorator(GameTestInstance test, ServerLevel level);

    public static readonly TestDecorator Direct = (test, level) =>
        new[] { new GameTestInfo(test, Rotation.None, level, RetryOptions.NoRetries()) };

    public static List<GameTestBatch> DivideIntoBatches(IEnumerable<GameTestInstance> allTests, TestDecorator decorator, ServerLevel level)
    {
        var groups = new Dictionary<TestEnvironmentDefinition<object>, List<GameTestInfo>>();
        foreach (var test in allTests)
        {
            foreach (var info in decorator(test, level))
            {
                if (!groups.TryGetValue(info.GetTest().Batch, out var list))
                    groups[info.GetTest().Batch] = list = new List<GameTestInfo>();
                list.Add(info);
            }
        }
        var batches = new List<GameTestBatch>();
        foreach (var (environment, infos) in groups)
        {
            var index = 0;
            for (var i = 0; i < infos.Count; i += 50)
            {
                batches.Add(new GameTestBatch(index++, infos.Skip(i).Take(50), environment));
            }
        }
        return batches;
    }

    public static GameTestRunner.GameTestBatcher FromGameTestInfo(int maxTestsPerBatch = 50)
        => new DelegateGameTestBatcher(infos =>
        {
            var list = infos.Where(i => i is not null).ToList();
            var groups = new Dictionary<TestEnvironmentDefinition<object>, List<GameTestInfo>>();
            foreach (var info in list)
            {
                if (!groups.TryGetValue(info.GetTest().Batch, out var group))
                    groups[info.GetTest().Batch] = group = new List<GameTestInfo>();
                group.Add(info);
            }
            var result = new List<GameTestBatch>();
            foreach (var (environment, group) in groups)
            {
                var index = 0;
                for (var i = 0; i < group.Count; i += Math.Max(1, maxTestsPerBatch))
                    result.Add(new GameTestBatch(index++, group.Skip(i).Take(maxTestsPerBatch), environment));
            }
            return result;
        });

    private sealed class DelegateGameTestBatcher(Func<IEnumerable<GameTestInfo>, IEnumerable<GameTestBatch>> batch)
        : GameTestRunner.GameTestBatcher
    {
        public IEnumerable<GameTestBatch> Batch(IEnumerable<GameTestInfo> infos) => batch(infos);
    }
}
