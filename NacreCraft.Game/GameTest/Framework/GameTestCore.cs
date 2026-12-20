using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using Action = System.Action;

namespace NacreCraft.Game.GameTest.Framework;

//RetryOptions immutable retry policy, maps to vanilla net.minecraft.gametest.framework.RetryOptions
public readonly record struct RetryOptions(int NumberOfTries, bool HaltOnFailure)
{
    private static readonly RetryOptions NoRetriesOptions = new(1, true);

    public static RetryOptions NoRetries() => NoRetriesOptions;
    public bool UnlimitedTries() => NumberOfTries < 1;

    public bool HasTriesLeft(int attempts, int successes)
    {
        var hasFailures = attempts != successes;
        var hasMoreAttempts = UnlimitedTries() || attempts < NumberOfTries;
        return hasMoreAttempts && !(hasFailures && HaltOnFailure);
    }

    public bool HasRetries() => NumberOfTries != 1;
}

//GameTestException base of test assertion/timeout failures, maps to vanilla GameTestException
public abstract class GameTestException : Exception
{
    protected GameTestException(string? message) : base(message) { }
    protected GameTestException(string? message, Exception? inner) : base(message, inner) { }
    public abstract Component GetDescription();
}

//GameTestAssertException assertion failure carrying the tick, maps to vanilla GameTestAssertException
public class GameTestAssertException : GameTestException
{
    protected readonly Component MessageComponent;
    protected readonly int Tick;

    public GameTestAssertException(Component message, int tick) : base(message.GetString())
    {
        MessageComponent = message;
        Tick = tick;
    }

    public override Component GetDescription()
        => Component.Translatable("test.error.tick", MessageComponent, Tick);

    public override string Message => GetDescription().GetString();
}

//GameTestAssertPosException assertion failure carrying absolute/relative position, maps to vanilla GameTestAssertPosException
public sealed class GameTestAssertPosException : GameTestAssertException
{
    private readonly BlockPos _absolutePos;
    private readonly BlockPos _relativePos;

    public GameTestAssertPosException(Component baseMessage, BlockPos absolutePos, BlockPos relativePos, int tick)
        : base(baseMessage, tick)
    {
        _absolutePos = absolutePos;
        _relativePos = relativePos;
    }

    public override Component GetDescription()
        => Component.Translatable("test.error.position", MessageComponent,
            _absolutePos.X, _absolutePos.Y, _absolutePos.Z,
            _relativePos.X, _relativePos.Y, _relativePos.Z, Tick);

    public Component GetMessageToShowAtBlock() => MessageComponent;
    public BlockPos GetRelativePos() => _relativePos;
    public BlockPos GetAbsolutePos() => _absolutePos;
}

//GameTestTimeoutException timeout reported after the max tick limit, maps to vanilla GameTestTimeoutException
public sealed class GameTestTimeoutException : GameTestException
{
    private readonly Component _message;
    public GameTestTimeoutException(Component message) : base(message.GetString()) => _message = message;
    public override Component GetDescription() => _message;
}

//UnknownGameTestException wraps unexpected exceptions thrown by a test body, maps to vanilla UnknownGameTestException
public sealed class UnknownGameTestException : GameTestException
{
    private readonly Exception _reason;
    public UnknownGameTestException(Exception reason) : base(reason.Message, reason) => _reason = reason;
    public Exception Reason => _reason;
    public override Component GetDescription() => Component.Translatable("test.error.unknown", _reason.Message);
}

//ExhaustedAttemptsException thrown when a flaky test runs out of attempts, maps to vanilla ExhaustedAttemptsException
public sealed class ExhaustedAttemptsException : Exception
{
    public ExhaustedAttemptsException(int attempts, int successes, GameTestInfo testInfo)
        : base($"Not enough successes: {successes} out of {attempts} attempts. Required successes: {testInfo.RequiredSuccesses()}. max attempts: {testInfo.MaxAttempts()}.", testInfo.GetError())
    {
    }
}

//GameTestEvent a delayed assertion inside a GameTestSequence, maps to vanilla GameTestEvent
public sealed class GameTestEvent
{
    public long? ExpectedDelay { get; }
    public long? MinimumDelay { get; }
    public Action Assertion { get; }

    private GameTestEvent(long? expectedDelay, long? minimumDelay, Action assertion)
    {
        ExpectedDelay = expectedDelay;
        MinimumDelay = minimumDelay;
        Assertion = assertion;
    }

    public static GameTestEvent Create(Action runnable) => new(null, null, runnable);
    public static GameTestEvent Create(long expectedTick, Action runnable) => new(expectedTick, null, runnable);
    public static GameTestEvent CreateWithMinimumDelay(long minimumDelay, Action runnable) => new(null, minimumDelay, runnable);
}

//GameTestListener listener for test lifecycle callbacks, maps to vanilla GameTestListener
public interface GameTestListener
{
    void TestStructureLoaded(GameTestInfo testInfo);
    void TestPassed(GameTestInfo testInfo, GameTestRunner runner);
    void TestFailed(GameTestInfo testInfo, GameTestRunner runner);
    void TestAddedForRerun(GameTestInfo original, GameTestInfo copy, GameTestRunner runner);
}

//GameTestBatchListener batch lifecycle callbacks, maps to vanilla GameTestBatchListener
public interface GameTestBatchListener
{
    void TestBatchStarting(GameTestBatch batch);
    void TestBatchFinished(GameTestBatch batch);
}

//TestReporter terminal test reporter, maps to vanilla TestReporter
public interface TestReporter
{
    void OnTestFailed(GameTestInfo testInfo);
    void OnTestSuccess(GameTestInfo testInfo);
    void Finish() { }
}

//GlobalTestReporter global reporter delegator, maps to vanilla GlobalTestReporter
public static class GlobalTestReporter
{
    private static TestReporter _delegate = new LogTestReporter();

    public static void ReplaceWith(TestReporter reporter) => _delegate = reporter;
    public static void OnTestFailed(GameTestInfo testInfo) => _delegate.OnTestFailed(testInfo);
    public static void OnTestSuccess(GameTestInfo testInfo) => _delegate.OnTestSuccess(testInfo);
    public static void Finish() => _delegate.Finish();
    public static TestReporter Current => _delegate;
}

//LogTestReporter default reporter logging required/optional failures, maps to vanilla LogTestReporter
public sealed class LogTestReporter : TestReporter
{
    public void OnTestFailed(GameTestInfo testInfo)
    {
        var pos = testInfo.GetTestBlockPos();
        var location = $"({pos.X},{pos.Y},{pos.Z})";
        var description = DescribeError(testInfo.GetError());
        if (testInfo.IsRequired())
            NacreCraft.Logging.Log.Error($"Test {testInfo.Id()} failed at {location}! {description}");
        else
            NacreCraft.Logging.Log.Warning($"(optional) Test {testInfo.Id()} failed at {location}. {description}");
    }

    public void OnTestSuccess(GameTestInfo testInfo) { }

    internal static string DescribeError(Exception? error)
    {
        if (error is null) return "null";
        var current = error;
        while (current.InnerException is not null) current = current.InnerException;
        return current.Message ?? current.ToString();
    }
}

//JUnitLikeTestReporter writes a JUnit-style XML test report on finish, maps to vanilla JUnitLikeTestReporter
public sealed class JUnitLikeTestReporter : TestReporter
{
    private readonly XElement _suite;
    private readonly XDocument _document;
    private readonly string _destination;
    private readonly System.Diagnostics.Stopwatch _stopwatch = System.Diagnostics.Stopwatch.StartNew();

    public JUnitLikeTestReporter(string destination)
    {
        _destination = destination;
        _suite = new XElement("testsuite",
            new XAttribute("timestamp", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")));
        _document = new XDocument(new XElement("testsuites", _suite));
    }

    private XElement CreateTestCase(GameTestInfo testInfo, string name)
    {
        var testcase = new XElement("testcase",
            new XAttribute("name", name),
            new XAttribute("classname", testInfo.GetStructure().ToString()),
            new XAttribute("time", (testInfo.GetRunTime() / 1000.0).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        _suite.Add(testcase);
        return testcase;
    }

    public void OnTestFailed(GameTestInfo testInfo)
    {
        var name = testInfo.Id().ToString();
        var message = testInfo.GetError()?.Message ?? "unknown";
        var testcase = CreateTestCase(testInfo, name);
        var pos = testInfo.GetTestBlockPos();
        testcase.Add(new XElement(testInfo.IsRequired() ? "failure" : "skipped",
            new XAttribute("message", $"({pos.X},{pos.Y},{pos.Z}) {message}")));
    }

    public void OnTestSuccess(GameTestInfo testInfo) => CreateTestCase(testInfo, testInfo.Id().ToString());

    public void Finish()
    {
        _stopwatch.Stop();
        _suite.SetAttributeValue("time", (_stopwatch.ElapsedMilliseconds / 1000.0).ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!string.IsNullOrEmpty(_destination))
            _document.Save(_destination);
    }

    public void Save(string file) => _document.Save(file);
}

//MultipleTestTracker tracks a group of tests and renders a compact progress bar, maps to vanilla MultipleTestTracker
public sealed class MultipleTestTracker
{
    private readonly List<GameTestInfo> _tests = new();
    private readonly List<GameTestListener> _listeners = new();

    public MultipleTestTracker() { }
    public MultipleTestTracker(IEnumerable<GameTestInfo> tests)
    {
        foreach (var test in tests) AddTestToTrack(test);
    }

    public void AddTestToTrack(GameTestInfo testInfo)
    {
        _tests.Add(testInfo);
        foreach (var listener in _listeners) testInfo.AddListener(listener);
    }

    public void AddListener(GameTestListener listener)
    {
        _listeners.Add(listener);
        foreach (var test in _tests) test.AddListener(listener);
    }

    public void AddFailureListener(Action<GameTestInfo> listener)
        => AddListener(new FailureForwarder(listener));

    public int GetFailedRequiredCount() => _tests.Count(t => t.HasFailed() && t.IsRequired());
    public int GetFailedOptionalCount() => _tests.Count(t => t.HasFailed() && t.IsOptional());
    public int GetDoneCount() => _tests.Count(t => t.IsDone());
    public bool HasFailedRequired() => GetFailedRequiredCount() > 0;
    public bool HasFailedOptional() => GetFailedOptionalCount() > 0;
    public IEnumerable<GameTestInfo> GetFailedRequired() => _tests.Where(t => t.HasFailed() && t.IsRequired());
    public IEnumerable<GameTestInfo> GetFailedOptional() => _tests.Where(t => t.HasFailed() && t.IsOptional());
    public int GetTotalCount() => _tests.Count;
    public bool IsDone() => GetDoneCount() == GetTotalCount();

    public string GetProgressBar()
    {
        var builder = new StringBuilder("[");
        foreach (var test in _tests)
        {
            if (!test.HasStarted()) builder.Append(' ');
            else if (test.HasSucceeded()) builder.Append('+');
            else if (test.HasFailed()) builder.Append(test.IsRequired() ? 'X' : 'x');
            else builder.Append('_');
        }
        return builder.Append(']').ToString();
    }

    public override string ToString() => GetProgressBar();
    public void Remove(GameTestInfo testInfo) => _tests.Remove(testInfo);

    private sealed class FailureForwarder(Action<GameTestInfo> listener) : GameTestListener
    {
        public void TestStructureLoaded(GameTestInfo testInfo) { }
        public void TestPassed(GameTestInfo testInfo, GameTestRunner runner) { }
        public void TestFailed(GameTestInfo testInfo, GameTestRunner runner) => listener(testInfo);
        public void TestAddedForRerun(GameTestInfo original, GameTestInfo copy, GameTestRunner runner) { }
    }
}

//FailedTestTracker remembers failed tests for /test runfailed, maps to vanilla FailedTestTracker
public static class FailedTestTracker
{
    private static readonly List<GameTestInstance> LastFailedTests = new();
    private static readonly object Sync = new();

    public static IEnumerable<GameTestInstance> GetLastFailedTests()
    {
        lock (Sync) return LastFailedTests.ToList();
    }

    public static void RememberFailedTest(GameTestInstance test)
    {
        lock (Sync) if (!LastFailedTests.Contains(test)) LastFailedTests.Add(test);
    }

    public static void ForgetFailedTests()
    {
        lock (Sync) LastFailedTests.Clear();
    }
}

//TestData test definition metadata, maps to vanilla net.minecraft.gametest.framework.TestData
public sealed record TestData<EnvironmentType>(
    EnvironmentType Environment,
    Identifier Structure,
    int MaxTicks,
    int SetupTicks,
    bool Required,
    Rotation Rotation,
    bool ManualOnly,
    int MaxAttempts,
    int RequiredSuccesses,
    bool SkyAccess,
    int Padding)
{
    public TestData(EnvironmentType environment, Identifier structure, int maxTicks, int setupTicks,
        bool required, Rotation rotation)
        : this(environment, structure, maxTicks, setupTicks, required, rotation, false, 1, 1, false, 0) { }

    public TestData(EnvironmentType environment, Identifier structure, int maxTicks, int setupTicks, bool required)
        : this(environment, structure, maxTicks, setupTicks, required, Rotation.None) { }

    public TestData<T> Map<T>(Func<EnvironmentType, T> mapper)
        => new(mapper(Environment), Structure, MaxTicks, SetupTicks, Required, Rotation, ManualOnly,
            MaxAttempts, RequiredSuccesses, SkyAccess, Padding);
}

//GeneratedTest generated test bundle, maps to vanilla GeneratedTest
public sealed record GeneratedTest(
    IReadOnlyDictionary<Identifier, TestData<Identifier>> Tests,
    Identifier FunctionId,
    Action<GameTestHelper> Function)
{
    public GeneratedTest(Identifier id, TestData<Identifier> testData, Action<GameTestHelper> function)
        : this(new Dictionary<Identifier, TestData<Identifier>> { [id] = testData }, id, function) { }
}
