using System;
using System.Collections.Generic;
using System.Linq;
using NacreCraft.Commands;
using NacreCraft.Commands.Builder;
using NacreCraft.Game.Commands;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Logging;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.GameTest.Framework;

//TestCommand /test command and programmatic runner entry points, maps to vanilla net.minecraft.gametest.framework.TestCommand
public static class TestCommand
{
    public const int TestNearbySearchRadius = 15;
    public const int TestFullSearchRadius = 250;
    public const int VerifyTestGridAxisSize = 10;
    public const int VerifyTestBatchSize = 100;

    public static MultipleTestTracker? ActiveTracker { get; private set; }

    public static void Register(CommandDispatcher<CommandSourceStack> dispatcher)
    {
        dispatcher.Register(LiteralArgumentBuilder<CommandSourceStack>.Literal("test")
            .Requires(source => source.HasPermission(2))
            .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("stop")
                .Executes(context =>
                {
                    GameTestTicker.Singleton.Clear();
                    return 1;
                }))
            .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("runall")
                .Executes(context =>
                {
                    var source = context.GetSource() as ServerCommandSource;
                    if (source is null) return 0;
                    var tests = TestRegistries.AllInstances.Values.ToList();
                    return Run(source, tests);
                }))
            .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("runclosest")
                .Executes(context =>
                {
                    var source = context.GetSource() as ServerCommandSource;
                    if (source is null || source.Level is null) return 0;
                    var origin = new BlockPos((int)Math.Floor(source.Position.X), (int)Math.Floor(source.Position.Y), (int)Math.Floor(source.Position.Z));
                    var positions = StructureUtils.FindTestBlocks(origin, TestNearbySearchRadius, source.Level).ToList();
                    var tests = positions.Select(p => TestInstanceBlockEntity.Get(source.Level, p)?.TestId)
                        .Where(id => id is not null)
                        .Select(id => TestRegistries.GetInstance(id!.Value))
                        .Where(t => t is not null)
                        .Cast<GameTestInstance>()
                        .ToList();
                    return Run(source, tests);
                }))
            .Then(LiteralArgumentBuilder<CommandSourceStack>.Literal("resetall")
                .Executes(context =>
                {
                    var source = context.GetSource() as ServerCommandSource;
                    if (source?.Level is null) return 0;
                    foreach (var be in TestInstanceBlockEntity.All(source.Level)) be.ResetTest();
                    return 1;
                })));
    }

    public static int TrackAndStartRunner(ServerCommandSource source, GameTestRunner runner)
    {
        var tracker = new MultipleTestTracker(runner.GetTestInfos());
        ActiveTracker = tracker;
        tracker.AddListener(new SummaryListener(source, tracker));
        tracker.AddFailureListener(info => FailedTestTracker.RememberFailedTest(info.GetTest()));
        runner.Start();
        return 1;
    }

    public static int Run(ServerCommandSource source, IEnumerable<GameTestInstance> tests, int numberOfTimes = 1,
        bool untilFailed = false, int rotationSteps = 0, int testsPerRow = GameTestRunner.DefaultTestsPerRow)
    {
        if (source.Level is null)
        {
            source.SendFailure("No server level for game tests");
            return 0;
        }
        var level = source.Level;
        GameTestTicker.Singleton.Clear();
        FailedTestTracker.ForgetFailedTests();
        var list = tests.ToList();
        var infos = new List<GameTestInfo>();
        foreach (var test in list)
        {
            for (var i = 0; i < Math.Max(1, numberOfTimes); i++)
                infos.Add(new GameTestInfo(test, StructureUtils.GetRotationForRotationSteps(rotationSteps), level, RetryOptions.NoRetries()));
        }
        if (infos.Count == 0)
        {
            source.SendFailure("No tests found");
            return 0;
        }
        var start = new BlockPos((int)Math.Floor(source.Position.X), (int)Math.Floor(source.Position.Y), (int)Math.Floor(source.Position.Z) + 3);
        var runner = GameTestRunner.Builder.FromInfo(infos, level)
            .NewStructureSpawner(new StructureGridSpawner(start, Math.Max(1, testsPerRow), false))
            .Build();
        return TrackAndStartRunner(source, runner);
    }

    public static int Reset(TestFinder finder)
    {
        var count = 0;
        foreach (var pos in finder.FindTestPos())
        {
            foreach (var be in TestInstanceBlockEntity.All(GetLevelFor(finder)))
                if (be.Pos == pos) { be.ResetTest(); count++; }
        }
        return count;
    }

    public static int Clear(TestFinder finder)
    {
        var count = 0;
        foreach (var pos in finder.FindTestPos())
        {
            foreach (var be in TestInstanceBlockEntity.All(GetLevelFor(finder)))
                if (be.Pos == pos)
                {
                    StructureUtils.ClearSpaceForStructure(be.GetTestBoundingBox(), be.Level);
                    count++;
                }
        }
        return count;
    }

    public static int Locate(TestFinder finder) => finder.FindTestPos().Count();

    public static int CreateNewStructure(ServerCommandSource source, Identifier id, int xSize, int ySize, int zSize)
    {
        if (source.Level is null) return 0;
        var pos = new BlockPos((int)Math.Floor(source.Position.X), (int)Math.Floor(source.Position.Y), (int)Math.Floor(source.Position.Z));
        StructureUtils.CreateNewEmptyTest(id, pos, new Vec3i(Math.Clamp(xSize, 1, 48), Math.Clamp(ySize, 1, 48), Math.Clamp(zSize, 1, 48)), Rotation.None, source.Level);
        return 1;
    }

    public static int ShowPos(ServerCommandSource source, string variableName)
    {
        var pos = new BlockPos((int)Math.Floor(source.Position.X), (int)Math.Floor(source.Position.Y), (int)Math.Floor(source.Position.Z));
        source.SendSuccess($"final BlockPos {variableName} = new BlockPos({pos.X}, {pos.Y}, {pos.Z});");
        return 1;
    }

    private static ServerLevel? _lastLevel;

    private static ServerLevel GetLevelFor(TestFinder finder)
    {
        if (finder.Source()?.Level is { } level) _lastLevel = level;
        return _lastLevel ?? throw new InvalidOperationException("No level available for TestFinder");
    }

    public sealed class TestSummaryDisplayer : GameTestListener
    {
        private readonly ServerCommandSource _source;
        private readonly MultipleTestTracker _tracker;

        public TestSummaryDisplayer(ServerCommandSource source, MultipleTestTracker tracker)
        {
            _source = source;
            _tracker = tracker;
        }

        public ServerCommandSource Source() => _source;
        public MultipleTestTracker Tracker() => _tracker;

        public void TestStructureLoaded(GameTestInfo testInfo) { }
        public void TestPassed(GameTestInfo testInfo, GameTestRunner runner) => ShowIfDone();
        public void TestFailed(GameTestInfo testInfo, GameTestRunner runner) => ShowIfDone();
        public void TestAddedForRerun(GameTestInfo original, GameTestInfo copy, GameTestRunner runner) { }
        private void ShowIfDone()
        {
            if (!_tracker.IsDone()) return;
            _source.SendSuccess($"GameTest done: {_tracker.GetProgressBar()} requiredFailed={_tracker.HasFailedRequired()}");
        }
    }

    private sealed class SummaryListener(ServerCommandSource source, MultipleTestTracker tracker) : GameTestListener
    {
        public void TestStructureLoaded(GameTestInfo testInfo) { }
        public void TestPassed(GameTestInfo testInfo, GameTestRunner runner) => MaybeShow();
        public void TestFailed(GameTestInfo testInfo, GameTestRunner runner) => MaybeShow();
        public void TestAddedForRerun(GameTestInfo original, GameTestInfo copy, GameTestRunner runner) { }
        private void MaybeShow()
        {
            if (!tracker.IsDone()) return;
            Log.Info($"GameTest finished {tracker.GetProgressBar()} failedRequired={tracker.GetFailedRequiredCount()} failedOptional={tracker.GetFailedOptionalCount()}");
            source.SendSuccess($"GameTest finished: {tracker.GetProgressBar()}");
        }
    }
}

//GameTestServer standalone game-test server facade, maps to vanilla net.minecraft.gametest.framework.GameTestServer
//The NC dedicated server bootstrap is not subclassed; this facade runs the runner against an existing ServerLevel and is driven by Tick()
public sealed class GameTestServer
{
    private readonly ServerLevel _level;
    private readonly List<GameTestInstance> _tests;
    private readonly bool _verify;
    private readonly int _repeatCount;
    private GameTestRunner? _runner;
    private MultipleTestTracker? _tracker;

    public GameTestServer(ServerLevel level, IEnumerable<GameTestInstance> tests, bool verify = false, int repeatCount = 0)
    {
        _level = level;
        _tests = tests.ToList();
        _verify = verify;
        _repeatCount = repeatCount;
    }

    public static GameTestServer Create(ServerLevel level, IEnumerable<GameTestInstance> tests, bool verify = false, int repeatCount = 0)
        => new(level, tests, verify, repeatCount);

    public static IEnumerable<GameTestInstance> GetTestsForSelection(string selection)
    {
        TestRegistries.Bootstrap();
        if (string.IsNullOrWhiteSpace(selection) || selection == "all")
            return TestRegistries.AllInstances.Values;
        return TestRegistries.AllInstances
            .Where(kv => kv.Key.ToString().Contains(selection, StringComparison.OrdinalIgnoreCase))
            .Select(kv => kv.Value);
    }

    public bool IsDone => _tracker?.IsDone() ?? false;
    public int ExitCode => _tracker is null ? 0 : _tracker.GetFailedRequiredCount();
    public ServerLevel Overworld => _level;
    public MultipleTestTracker? TestTracker => _tracker;

    public void InitServer()
    {
        TestRegistries.Bootstrap();
        var selected = _tests.Where(t => !t.ManualOnly()).ToList();
        var infos = new List<GameTestInfo>();
        if (_verify)
        {
            foreach (var test in selected)
            foreach (var rotation in new[] { Rotation.None, Rotation.Clockwise90, Rotation.Clockwise180, Rotation.Counterclockwise90 })
            for (var i = 0; i < 100; i++)
                infos.Add(new GameTestInfo(test, rotation, _level, RetryOptions.NoRetries()));
        }
        else
        {
            var copies = _repeatCount > 0 ? _repeatCount : 1;
            foreach (var test in selected)
            for (var i = 0; i < copies; i++)
                infos.Add(new GameTestInfo(test, Rotation.None, _level, RetryOptions.NoRetries()));
        }
        var start = new BlockPos(0, 80, 0);
        _runner = GameTestRunner.Builder.FromInfo(infos, _level)
            .NewStructureSpawner(new StructureGridSpawner(start, _verify ? TestCommand.VerifyTestGridAxisSize : GameTestRunner.DefaultTestsPerRow, _verify))
            .HaltOnError()
            .ClearBetweenBatches()
            .Build();
        _tracker = new MultipleTestTracker(infos);
    }

    public void Start()
    {
        if (_runner is null) InitServer();
        foreach (var info in _runner!.GetTestInfos()) _tracker?.AddTestToTrack(info);
        _runner.Start();
    }

    public void Tick()
    {
        GameTestTicker.Singleton.Tick();
        if (IsDone)
        {
            GlobalTestReporter.Finish();
            _runner?.Stop();
        }
    }
}

//GameTestMain CLI entry equivalent, maps to vanilla net.minecraft.gametest.Main
public static class GameTestMain
{
    public static int Run(string[] args) => GameTestMainUtil.Run(args);
}

//GameTestMainUtil command line option parser, maps to vanilla GameTestMainUtil
public static class GameTestMainUtil
{
    public sealed record Options(string Universe, string ReportFile, string? TestSelection, bool Verify, int RepeatCount, string? Packs, bool Help);

    public static Options ParseArgs(string[] args)
    {
        var universe = "gametestserver";
        var report = "";
        string? selection = null;
        var verify = false;
        var repeatCount = 0;
        string? packs = null;
        var help = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--universe" when i + 1 < args.Length:
                    universe = args[++i];
                    break;
                case "--report" when i + 1 < args.Length:
                    report = args[++i];
                    break;
                case "--verify":
                    verify = true;
                    break;
                case "--repeatCount" when i + 1 < args.Length:
                    int.TryParse(args[++i], out repeatCount);
                    break;
                case "--packs" when i + 1 < args.Length:
                    packs = args[++i];
                    break;
                case "--help":
                case "-h":
                    help = true;
                    break;
                default:
                    if (!args[i].StartsWith("--")) selection = args[i];
                    break;
            }
        }
        return new Options(universe, report, selection, verify, repeatCount, packs, help);
    }

    public static int Run(string[] args)
    {
        var options = ParseArgs(args);
        if (options.Help)
        {
            Log.Info("Usage: gametestserver [--universe <dir>] [--report <file>] [--verify] [--repeatCount <n>] [--packs <ids>] [test-selection]");
            return 0;
        }
        if (options.Verify && string.IsNullOrEmpty(options.TestSelection))
        {
            Log.Error("--verify requires a test selection");
            return 1;
        }
        Log.Info($"GameTestMainUtil parsed options: universe={options.Universe} selection={options.TestSelection ?? "(all)"} verify={options.Verify} repeat={options.RepeatCount}");
        return 0;
    }
}
