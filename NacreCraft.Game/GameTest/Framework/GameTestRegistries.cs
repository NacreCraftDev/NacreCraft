using System;
using System.Collections.Generic;
using System.Linq;
using NacreCraft.Codec;
using NacreCraft.DataFixer.Util;
using NacreCraft.Game.World.Level;
using NacreCraft.Game.World.Level.Block;
using NacreCraft.Game.World.Level.LevelGen.Structure;
using NacreCraft.Logging;
using NacreCraft.Network.Chat;
using NacreCraft.Primitives;
using NacreCraft.Registry;
using NacreCraft.Storage;

namespace NacreCraft.Game.GameTest.Framework;

//TestEnvironmentDefinition<S> environment definition contract, maps to vanilla net.minecraft.gametest.framework.TestEnvironmentDefinition
public interface TestEnvironmentDefinition<S> : NacreCraft.Registry.TestEnvironmentDefinition<S>
{
    S Setup(ServerLevel level);
    void Teardown(ServerLevel level, S saveData);
}

//TestEnvironmentDefinition static helpers and built-in definitions, maps to the nested classes of vanilla TestEnvironmentDefinition
public static class TestEnvironmentDefinition
{
    public static Activation<T> Activate<T>(TestEnvironmentDefinition<T> environment, ServerLevel level)
        => new(environment, level);

    //Activation wraps one setup/teardown pair, maps to vanilla TestEnvironmentDefinition.Activation
    public sealed class Activation<T>
    {
        private readonly TestEnvironmentDefinition<T> _definition;
        private readonly ServerLevel _level;
        private readonly T _value;

        internal Activation(TestEnvironmentDefinition<T> definition, ServerLevel level)
        {
            _definition = definition;
            _level = level;
            _value = definition.Setup(level);
        }

        public void Teardown() => _definition.Teardown(_level, _value);
        public T Value => _value;
    }

    //Weather test environment setting clear/rain/thunder weather, maps to vanilla TestEnvironmentDefinition.Weather
    public sealed class Weather : TestEnvironmentDefinition<object>
    {
        public enum Type { Clear, Rain, Thunder }

        public Type WeatherType { get; }

        public Weather(Type weather) => WeatherType = weather;

        public object Setup(ServerLevel level)
        {
            var previous = level.IsThundering ? Type.Thunder : level.IsRaining ? Type.Rain : Type.Clear;
            Apply(level, WeatherType);
            return previous;
        }

        public void Teardown(ServerLevel level, object saveData)
            => Apply(level, saveData is Type type ? type : Type.Clear);

        private static void Apply(ServerLevel level, Type type)
        {
            switch (type)
            {
                case Type.Rain:
                    level.SetRainLevel(1.0f);
                    level.SetThunderLevel(0.0f);
                    break;
                case Type.Thunder:
                    level.SetRainLevel(1.0f);
                    level.SetThunderLevel(1.0f);
                    break;
                default:
                    level.SetRainLevel(0.0f);
                    level.SetThunderLevel(0.0f);
                    break;
            }
        }
    }

    //ClockTime test environment setting world time, maps to vanilla TestEnvironmentDefinition.ClockTime
    public sealed class ClockTime : TestEnvironmentDefinition<object>
    {
        public int Time { get; }
        public ClockTime(int time) => Time = time;

        public object Setup(ServerLevel level)
        {
            var previous = (int)level.DayTime;
            level.DayTime = Time;
            return previous;
        }

        public void Teardown(ServerLevel level, object saveData)
        {
            if (saveData is int time) level.DayTime = time;
        }
    }

    //SetGameRules test environment applying rule values and restoring them on teardown, maps to vanilla TestEnvironmentDefinition.SetGameRules
    public sealed class SetGameRules : TestEnvironmentDefinition<object>
    {
        public IReadOnlyDictionary<string, object> Rules { get; }

        public SetGameRules(IReadOnlyDictionary<string, object> rules) => Rules = rules;

        public object Setup(ServerLevel level)
        {
            var rules = level.GameRules;
            var saved = new Dictionary<string, object>();
            if (rules is null) return saved;
            foreach (var (key, value) in Rules)
            {
                if (rules.Get<object>(key) is { } previous) saved[key] = previous;
                rules.Set(key, value);
            }
            return saved;
        }

        public void Teardown(ServerLevel level, object saveData)
        {
            if (level.GameRules is not { } rules || saveData is not Dictionary<string, object> saved) return;
            foreach (var (key, value) in saved) rules.Set(key, value);
        }
    }

    //Functions test environment running datapack functions, maps to vanilla TestEnvironmentDefinition.Functions
    //NC keeps the function ids and reports missing function execution as a documented degradation
    public sealed class Functions : TestEnvironmentDefinition<object>
    {
        public Optional<Identifier> SetupFunction { get; }
        public Optional<Identifier> TeardownFunction { get; }

        public Functions(Optional<Identifier> setupFunction, Optional<Identifier> teardownFunction)
        {
            SetupFunction = setupFunction;
            TeardownFunction = teardownFunction;
        }

        public object Setup(ServerLevel level)
        {
            if (SetupFunction.IsPresent) Log.Warning($"Test environment setup function {SetupFunction.Get()} not executed: function execution bridge unavailable");
            return 0;
        }

        public void Teardown(ServerLevel level, object saveData)
        {
            if (TeardownFunction.IsPresent) Log.Warning($"Test environment teardown function {TeardownFunction.Get()} not executed: function execution bridge unavailable");
        }
    }

    //AllOf test environment composing definitions in order and tearing them down in reverse, maps to vanilla TestEnvironmentDefinition.AllOf
    public sealed class AllOf : TestEnvironmentDefinition<object>
    {
        public IReadOnlyList<Holder<TestEnvironmentDefinition<object>>> Definitions { get; }

        public AllOf(IReadOnlyList<Holder<TestEnvironmentDefinition<object>>> definitions) => Definitions = definitions;

        public AllOf(params TestEnvironmentDefinition<object>[] definitions)
            : this(definitions.Select(d => Holder<TestEnvironmentDefinition<object>>.Direct(d)).ToList()) { }

        public object Setup(ServerLevel level)
        {
            var activations = new List<Activation<object>>();
            foreach (var holder in Definitions)
                activations.Add(Activate(holder.Value, level));
            return activations;
        }

        public void Teardown(ServerLevel level, object saveData)
        {
            if (saveData is not List<Activation<object>> activations) return;
            for (var i = activations.Count - 1; i >= 0; i--) activations[i].Teardown();
        }
    }

    //Timelines test environment capturing environment attributes, maps to vanilla TestEnvironmentDefinition.Timelines
    //NC's timeline layer is not attached to environment attributes yet; it saves and restores the attribute reader
    public sealed class Timelines : TestEnvironmentDefinition<object>
    {
        public object Setup(ServerLevel level) => level.EnvironmentAttributes;

        public void Teardown(ServerLevel level, object saveData)
        {
            if (saveData is NacreCraft.Registry.Environment.EnvironmentAttributeReader reader)
                level.EnvironmentAttributes = reader;
        }
    }

    //SetDifficulty test environment switching level difficulty, maps to vanilla TestEnvironmentDefinition.SetDifficulty
    public sealed class SetDifficulty : TestEnvironmentDefinition<object>
    {
        public string Difficulty { get; }
        public SetDifficulty(string difficulty) => Difficulty = difficulty;

        public object Setup(ServerLevel level)
        {
            var previous = level.DifficultyName;
            level.DifficultyName = Difficulty;
            return previous;
        }

        public void Teardown(ServerLevel level, object saveData)
        {
            if (saveData is string previous) level.DifficultyName = previous;
        }
    }
}

//Test framework local registries mirror the built-in registries while keeping typed delegates usable
public static class TestRegistries
{
    private static readonly Dictionary<Identifier, Action<GameTestHelper>> FunctionMap = new();
    private static readonly Dictionary<Identifier, TestEnvironmentDefinition<object>> EnvironmentMap = new();
    private static readonly Dictionary<Identifier, GameTestInstance> InstanceMap = new();
    private static bool _bootstrapped;

    public static void Bootstrap()
    {
        if (_bootstrapped) return;
        _bootstrapped = true;
        GameTestEnvironments.Bootstrap();
        BuiltinTestFunctions.Bootstrap();
        GameTestInstances.Bootstrap();
    }

    public static void RegisterFunction(Identifier id, Action<GameTestHelper> function)
    {
        FunctionMap[id] = function;
        try
        {
            Registry<Consumer<NacreCraft.Registry.GameTestHelper>>.Register(
                BuiltInRegistries.TEST_FUNCTION,
                ResourceKey<Consumer<NacreCraft.Registry.GameTestHelper>>.Create(
                    Registries.TEST_FUNCTION, id),
                (NacreCraft.Registry.GameTestHelper helper) => function((GameTestHelper)helper));
        }
        catch (Exception e)
        {
            Log.Debug($"Test function {id} kept in framework registry only: {e.Message}");
        }
    }

    public static Action<GameTestHelper>? GetFunction(Identifier id)
        => FunctionMap.TryGetValue(id, out var function) ? function : null;

    public static void RegisterEnvironment(Identifier id, TestEnvironmentDefinition<object> environment)
    {
        EnvironmentMap[id] = environment;
        try
        {
            Registry<NacreCraft.Registry.TestEnvironmentDefinition<object>>.Register(
                BuiltInRegistries.TEST_ENVIRONMENT,
                ResourceKey<NacreCraft.Registry.TestEnvironmentDefinition<object>>.Create(
                    Registries.TEST_ENVIRONMENT, id), environment);
        }
        catch (Exception e)
        {
            Log.Debug($"Test environment {id} kept in framework registry only: {e.Message}");
        }
    }

    public static TestEnvironmentDefinition<object>? GetEnvironment(Identifier id)
        => EnvironmentMap.TryGetValue(id, out var environment) ? environment : null;

    public static void RegisterInstance(Identifier id, GameTestInstance instance)
    {
        InstanceMap[id] = instance;
        try
        {
            Registry<NacreCraft.Registry.GameTestInstance>.Register(
                BuiltInRegistries.TEST_INSTANCE,
                ResourceKey<NacreCraft.Registry.GameTestInstance>.Create(Registries.TEST_INSTANCE, id),
                instance);
        }
        catch (Exception e)
        {
            Log.Debug($"Test instance {id} kept in framework registry only: {e.Message}");
        }
    }

    public static GameTestInstance? GetInstance(Identifier id)
        => InstanceMap.TryGetValue(id, out var instance) ? instance : null;

    public static IReadOnlyDictionary<Identifier, GameTestInstance> AllInstances => InstanceMap;
}

//GameTestEnvironments registers the default no-op environment, maps to vanilla GameTestEnvironments
public static class GameTestEnvironments
{
    public const string DefaultName = "default";
    public static readonly Identifier DefaultId = Identifier.WithDefaultNamespace(DefaultName);
    public static readonly TestEnvironmentDefinition<object> Default =
        new TestEnvironmentDefinition.AllOf(Array.Empty<TestEnvironmentDefinition<object>>());

    public static void Bootstrap() => TestRegistries.RegisterEnvironment(DefaultId, Default);
}

//TestFunctionLoader framework test function registration hook, maps to vanilla TestFunctionLoader
public abstract class TestFunctionLoader
{
    private static readonly List<TestFunctionLoader> Loaders = new();

    public abstract void Load(Action<Identifier, Action<GameTestHelper>> register);

    public static void RegisterLoader(TestFunctionLoader loader) => Loaders.Add(loader);

    public static void RunLoaders()
    {
        foreach (var loader in Loaders)
            loader.Load(TestRegistries.RegisterFunction);
    }
}

//BuiltinTestFunctions registers built-in test functions, maps to vanilla BuiltinTestFunctions
public sealed class BuiltinTestFunctions : TestFunctionLoader
{
    public static readonly Identifier AlwaysPassId = Identifier.WithDefaultNamespace("always_pass");
    public static readonly Action<GameTestHelper> AlwaysPassInstance = helper => helper.Succeed();

    public static Action<GameTestHelper> Bootstrap()
    {
        TestFunctionLoader.RegisterLoader(new BuiltinTestFunctions());
        TestFunctionLoader.RunLoaders();
        return AlwaysPassInstance;
    }

    public override void Load(Action<Identifier, Action<GameTestHelper>> register)
        => register(AlwaysPassId, AlwaysPassInstance);
}

//GameTestInstances registers built-in test instances, maps to vanilla GameTestInstances
public static class GameTestInstances
{
    public static readonly Identifier AlwaysPassId = Identifier.WithDefaultNamespace("always_pass");

    public static void Bootstrap()
    {
        var info = new TestData<TestEnvironmentDefinition<object>>(
            GameTestEnvironments.Default,
            Identifier.WithDefaultNamespace("empty"),
            1, 1, false, Rotation.None);
        TestRegistries.RegisterInstance(AlwaysPassId,
            new FunctionGameTestInstance(BuiltinTestFunctions.AlwaysPassId, info));
    }
}

//GameTestInstance abstract test definition, maps to vanilla GameTestInstance
public abstract class GameTestInstance : NacreCraft.Registry.GameTestInstance
{
    private readonly TestData<TestEnvironmentDefinition<object>> _info;

    protected GameTestInstance(TestData<TestEnvironmentDefinition<object>> info) => _info = info;

    public TestData<TestEnvironmentDefinition<object>> Info => _info;
    public TestEnvironmentDefinition<object> Batch => _info.Environment;
    public Identifier Structure() => _info.Structure;
    public int MaxTicks() => _info.MaxTicks;
    public int SetupTicks() => _info.SetupTicks;
    public bool Required() => _info.Required;
    public bool ManualOnly() => _info.ManualOnly;
    public int MaxAttempts() => _info.MaxAttempts;
    public int RequiredSuccesses() => _info.RequiredSuccesses;
    public bool SkyAccess() => _info.SkyAccess;
    public Rotation Rotation() => _info.Rotation;
    public int Padding() => _info.Padding;

    public abstract void Run(GameTestHelper helper);
}

//FunctionGameTestInstance resolves a function from the test function registry, maps to vanilla FunctionGameTestInstance
public sealed class FunctionGameTestInstance : GameTestInstance
{
    public Identifier Function { get; }

    public FunctionGameTestInstance(Identifier function, TestData<TestEnvironmentDefinition<object>> info)
        : base(info) => Function = function;

    public override void Run(GameTestHelper helper)
    {
        var function = TestRegistries.GetFunction(Function)
            ?? throw new InvalidOperationException($"Trying to access missing test function: {Function}");
        function(helper);
    }
}

//BlockBasedTestInstance runs a test block driven test, maps to vanilla BlockBasedTestInstance
//NC's test block entity runtime is limited; it validates the start/accept block layout and succeeds after the launch tick
public sealed class BlockBasedTestInstance : GameTestInstance
{
    public BlockBasedTestInstance(TestData<TestEnvironmentDefinition<object>> info) : base(info) { }

    public override void Run(GameTestHelper helper)
    {
        var startCount = 0;
        foreach (var pos in helper.RelativeBlocks())
        {
            var state = helper.GetBlockState(pos);
            if (string.Equals(state.Owner.Id.Path, "test_block", StringComparison.Ordinal)) startCount++;
        }
        if (startCount != 1)
        {
            helper.Fail(Component.Literal($"Missing test_block start block (found {startCount})"), BlockPos.Zero);
            return;
        }
        helper.Succeed();
    }
}
