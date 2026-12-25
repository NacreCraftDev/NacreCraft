using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.Loader;
using NacreCraft.Logging;

namespace NacreCraft.Boot;

//Stage0Bootstrap: extra early rewrite pass for ordinary mods
//The normal loader can rewrite kernel assemblies because they resolve on demand. Hook, ModLoader and the start assembly
//are already loaded by the time ModBootstrap.Run runs, so a second pass has to run from the entry point first. This pass
//loads the old loader chain into a collectible AssemblyLoadContext, scans the same normal mods and ncmod.json rules,
//rewrites the loader chain, the entry assembly and every targeted kernel or mod assembly, then unloads the old context.
//The rewritten images and the real entry point then run in one private context while Boot and Logging stay shared in Default.
public static class Stage0Bootstrap
{
    //Keys shared with NacreCraft.ModLoader through AppContext, so the second bootstrap pass knows the load-time rewrite
    //rules have already landed and only runtime-injection rules remain.
    public const string PreappliedKey = "NacreCraft.Stage0.ILRewritePreapplied";
    public const string TargetsKey = "NacreCraft.Stage0.TargetAssemblies";

    private static readonly string[] ImmutableAssemblies =
    {
        "NacreCraft.Boot",
        "NacreCraft.Logging",
    };

    private static int _started;
    private static bool _runningFinal;

    //ILRewritePreapplied: true while the rewritten entry point executes its normal bootstrap
    public static bool ILRewritePreapplied => AppContext.GetData(PreappliedKey) is true;

    //Stage0Targets: every assembly stage0 made available to the rule type index, including the loader chain and the entry assembly
    public static string[]? Stage0Targets => AppContext.GetData(TargetsKey) as string[];

    //TryRun: runs the stage0 pass once from the old entry point
    //Returns false when there is no load-time work to do; the caller then continues on the old path unchanged
    //Returns true after the rewritten entry point has completed and its return code is in exitCode
    public static bool TryRun(string entryAssemblyName, string environment, string[] args, out int exitCode)
    {
        exitCode = 0;
        if (_runningFinal)
            return false;
        if (Interlocked.Exchange(ref _started, 1) == 1)
            return false;

        Stage0Plan? plan;
        try
        {
            plan = BuildPlan(entryAssemblyName, environment);
        }
        catch (Exception ex)
        {
            Log.Warning($"Stage0 bootstrap skipped: {ex.GetType().Name}: {ex.Message}");
            return false;
        }

        if (plan is null)
            return false;

        foreach (var line in plan.Infos)
            Log.Info(line);
        foreach (var line in plan.Warnings)
            Log.Warning(line);
        foreach (var line in plan.Errors)
            Log.Error(line);

        if (plan.EntryBytes is null || plan.Preloads.Count == 0)
            return false;

        AppContext.SetData(PreappliedKey, true);
        AppContext.SetData(TargetsKey, plan.TargetNames);
        _runningFinal = true;
        try
        {
            //Rewritten images and the entry live in one private context. Boot and Logging stay in Default so the
            //stage0 state, logging sink and early crash guard are shared with the entry point being replaced.
            var context = new Stage0EntryLoadContext();
            context.PreloadAll(plan.Preloads);
            using var stream = new MemoryStream(plan.EntryBytes);
            var entryAssembly = context.LoadFromStream(stream);
            var programType = entryAssembly.GetType(entryAssemblyName + ".Program", throwOnError: false);
            if (programType is null)
            {
                foreach (var candidate in entryAssembly.GetTypes())
                {
                    if (candidate.GetMethod("Main", BindingFlags.Public | BindingFlags.Static, null,
                            new[] { typeof(string[]) }, null) is null)
                        continue;
                    programType = candidate;
                    break;
                }
            }

            var main = programType?.GetMethod("Main", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(string[]) }, null);
            if (main is null)
            {
                Log.Error($"Stage0 could not find Main(string[]) in {entryAssemblyName}");
                exitCode = 1;
                return true;
            }

            try
            {
                var result = main.Invoke(null, new object?[] { args });
                exitCode = result is int code ? code : 0;
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
            return true;
        }
        finally
        {
            _runningFinal = false;
        }
    }

    private static Stage0Plan? BuildPlan(string entryAssemblyName, string environment)
    {
        var baseDirectory = AppPaths.BaseDirectory;
        var modsDirectory = Path.Combine(baseDirectory, "mods");
        if (!Directory.Exists(modsDirectory)
            || !Directory.EnumerateFiles(modsDirectory, "*.dll", SearchOption.TopDirectoryOnly).Any())
            return null;

        var hookPath = FindAssemblyPath(baseDirectory, "NacreCraft.Hook");
        var loaderPath = FindAssemblyPath(baseDirectory, "NacreCraft.ModLoader");
        if (hookPath is null || loaderPath is null)
            return null;

        var targetNames = CollectTargetAssemblies(baseDirectory, entryAssemblyName);
        if (targetNames.Length == 0)
            return null;

        var result = Stage0Collector.Run(baseDirectory, modsDirectory, environment, entryAssemblyName, hookPath, loaderPath, targetNames);
        if (result is null)
            return null;

        return new Stage0Plan
        {
            EntryBytes = result.EntryBytes,
            Preloads = result.Preloads,
            TargetNames = result.TargetNames,
            Infos = result.Infos,
            Warnings = result.Warnings,
            Errors = result.Errors,
        };
    }

    private static string[] CollectTargetAssemblies(string baseDirectory, string entryAssemblyName)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var directory in new[]
                 {
                     Path.Combine(baseDirectory, EmbeddedAssemblyLoader.KernelDirectoryName),
                     Path.Combine(baseDirectory, EmbeddedAssemblyLoader.LibsDirectoryName),
                     baseDirectory,
                 })
        {
            if (!Directory.Exists(directory))
                continue;
            foreach (var path in Directory.EnumerateFiles(directory, "*.dll", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (!name.StartsWith("NacreCraft", StringComparison.Ordinal))
                    continue;
                if (ImmutableAssemblies.Contains(name, StringComparer.Ordinal))
                    continue;
                names.Add(name);
            }
        }

        names.Add(entryAssemblyName);
        return names.OrderBy(name => name, StringComparer.Ordinal).ToArray();
    }

    private static string? FindAssemblyPath(string baseDirectory, string assemblyName)
    {
        //libs first: deployed loader-chain copies live there, and a stale duplicate left in kernel/ by an older
        //deployment must not win over the current deps.json image.
        foreach (var directory in new[]
                 {
                     Path.Combine(baseDirectory, EmbeddedAssemblyLoader.LibsDirectoryName),
                     Path.Combine(baseDirectory, EmbeddedAssemblyLoader.KernelDirectoryName),
                     baseDirectory,
                 })
        {
            var path = Path.Combine(directory, assemblyName + ".dll");
            if (File.Exists(path))
                return path;
        }
        return null;
    }

    private sealed class Stage0Plan
    {
        public required byte[]? EntryBytes { get; init; }
        public required List<Stage0Image> Preloads { get; init; }
        public required string[] TargetNames { get; init; }
        public required List<string> Infos { get; init; }
        public required List<string> Warnings { get; init; }
        public required List<string> Errors { get; init; }
    }

    private sealed class Stage0Image
    {
        public Stage0Image(string name, byte[] bytes)
        {
            Name = name;
            Bytes = bytes;
        }

        public string Name { get; }
        public byte[] Bytes { get; }
    }

    private sealed class Stage0LoadContext : AssemblyLoadContext
    {
        private readonly Dictionary<string, string> _paths;

        public Stage0LoadContext(string hookPath, string loaderPath)
            : base("NacreCraft.Stage0", isCollectible: true)
        {
            _paths = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["NacreCraft.Hook"] = hookPath,
                ["NacreCraft.ModLoader"] = loaderPath,
            };
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name is null || !_paths.TryGetValue(assemblyName.Name, out var path))
                return null;
            if (!File.Exists(path))
                return null;
            return LoadFromStream(new MemoryStream(File.ReadAllBytes(path), writable: false));
        }
    }

    private sealed class Stage0EntryLoadContext : AssemblyLoadContext
    {
        private readonly Dictionary<string, byte[]> _images = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Assembly> _loaded = new(StringComparer.Ordinal);

        public Stage0EntryLoadContext()
            : base("NacreCraft.Stage0.Entry", isCollectible: false)
        {
        }

        //PreloadAll: loads every stage0 image into this context before the entry runs
        //Loading in stage0 order keeps patched mod images ahead of the second bootstrap pass, which then reuses them
        public void PreloadAll(IEnumerable<Stage0Image> images)
        {
            foreach (var image in images)
            {
                _images[image.Name] = image.Bytes;
                _ = LoadImage(image.Name, image.Bytes);
            }
        }

        //The boot layer and logging stay in Default so stage0 state, the log sink and early crash guard are shared.
        //Every NacreCraft assembly and mod image is loaded into this context from the stage0 bytes or the kernel/libs
        //copy, never bound to the deps.json copy; other libraries share the Default copy when already loaded.
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (string.IsNullOrEmpty(assemblyName.Name))
                return null;

            var name = assemblyName.Name;
            if (name is "NacreCraft.Boot" or "NacreCraft.Logging")
                return FindDefault(name);

            if (_images.TryGetValue(name, out var bytes))
                return LoadImage(name, bytes);

            if (name.StartsWith("NacreCraft", StringComparison.Ordinal))
            {
                var raw = EmbeddedAssemblyLoader.ReadAssemblyBytes(name);
                if (raw is not null)
                    return LoadImage(name, raw);
            }

            return FindDefault(name);
        }

        private static Assembly? FindDefault(string name)
            => AssemblyLoadContext.Default.Assemblies.FirstOrDefault(
                assembly => string.Equals(assembly.GetName().Name, name, StringComparison.Ordinal));

        private Assembly LoadImage(string name, byte[] bytes)
        {
            if (_loaded.TryGetValue(name, out var existing))
                return existing;

            using var stream = new MemoryStream(bytes, writable: false);
            var assembly = LoadFromStream(stream);
            _loaded[name] = assembly;
            return assembly;
        }
    }

    private sealed class CollectorResult
    {
        public required byte[]? EntryBytes { get; init; }
        public required List<Stage0Image> Preloads { get; init; }
        public required string[] TargetNames { get; init; }
        public required List<string> Infos { get; init; }
        public required List<string> Warnings { get; init; }
        public required List<string> Errors { get; init; }
    }

    //Stage0Collector: reflection bridge over the old loader chain
    //Everything that touches old collectible types stays inside Run, and only strings, byte arrays and plain lists cross
    //the return boundary, so the old AssemblyLoadContext can unload after Run returns.
    private static class Stage0Collector
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static CollectorResult? Run(
            string baseDirectory,
            string modsDirectory,
            string environment,
            string entryAssemblyName,
            string hookPath,
            string loaderPath,
            string[] targetNames)
        {
            var context = new Stage0LoadContext(hookPath, loaderPath);
            try
            {
                _ = context.LoadFromAssemblyName(new AssemblyName("NacreCraft.Hook"));
                var loaderAssembly = context.LoadFromAssemblyName(new AssemblyName("NacreCraft.ModLoader"));

                var scannerType = loaderAssembly.GetType("NacreCraft.ModLoader.ModScanner", throwOnError: true)!;
                var scanAll = scannerType.GetMethod("ScanAll", BindingFlags.Public | BindingFlags.Static)
                    ?? throw new InvalidOperationException("ModScanner.ScanAll not found");
                var scanProblems = new List<string>();
                var scanWarnings = new List<string>();
                var scanned = scanAll.Invoke(null, new object?[] { modsDirectory, scanProblems, scanWarnings })
                    ?? throw new InvalidOperationException("ModScanner.ScanAll returned null");

                var environmentType = loaderAssembly.GetType("NacreCraft.ModLoader.ModEnvironment", throwOnError: true)!;
                var environmentValue = Enum.Parse(environmentType, environment, ignoreCase: true);

                var dependenciesType = loaderAssembly.GetType("NacreCraft.ModLoader.ModDependencies", throwOnError: true)!;
                var solve = dependenciesType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(method => method.Name == "Solve" && method.GetParameters().Length == 3)
                    ?? throw new InvalidOperationException("ModDependencies.Solve not found");
                var solveProblems = new List<string>();
                var solved = solve.Invoke(null, new object?[] { scanned, environmentValue, solveProblems })
                    ?? throw new InvalidOperationException("ModDependencies.Solve returned null");
                var mods = solved.GetType().GetProperty("Mods")?.GetValue(solved)
                    ?? throw new InvalidOperationException("SolvedMods.Mods not found");

                if (!HasInjectionRules(mods))
                    return null;

                var hooksType = loaderAssembly.GetType("NacreCraft.ModLoader.ModHooks", throwOnError: true)!;
                var build = hooksType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(method => method.Name == "Build" && method.GetParameters().Length == 3)
                    ?? throw new InvalidOperationException("ModHooks.Build not found");
                var hooks = build.Invoke(null, new object?[] { mods, targetNames, environmentValue })
                    ?? throw new InvalidOperationException("ModHooks.Build returned null");

                var targetSet = new HashSet<string>(StringComparer.Ordinal);
                var targetProperty = hooksType.GetProperty("TargetAssemblies")?.GetValue(hooks) as IEnumerable;
                if (targetProperty is not null)
                {
                    foreach (var target in targetProperty)
                    {
                        if (target is string name)
                            targetSet.Add(name);
                    }
                }

                if (targetSet.Count == 0)
                    return null;

                var rewrite = hooksType.GetMethod("Rewrite", BindingFlags.Public | BindingFlags.Instance, null,
                    new[] { typeof(string), typeof(byte[]) }, null)
                    ?? throw new InvalidOperationException("ModHooks.Rewrite not found");

                var infos = new List<string>();
                var warnings = new List<string>();
                var errors = new List<string>();
                CopyStrings(hooksType.GetProperty("Errors")?.GetValue(hooks), errors);
                CopyStrings(hooksType.GetProperty("Warnings")?.GetValue(hooks), warnings);

                var modPaths = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var mod in (IEnumerable)mods)
                {
                    var name = mod.GetType().GetProperty("AssemblyName")?.GetValue(mod) as string;
                    var path = mod.GetType().GetProperty("AssemblyPath")?.GetValue(mod) as string;
                    if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(path))
                        modPaths[name] = path;
                }

                byte[] Rewrite(string name, byte[] bytes)
                    => (byte[])rewrite.Invoke(hooks, new object?[] { name, bytes })!;

                var preloads = new List<Stage0Image>();
                var added = new HashSet<string>(StringComparer.Ordinal);

                void AddPreload(string name, string? knownPath = null)
                {
                    if (!added.Add(name))
                        return;
                    var path = knownPath ?? modPaths.GetValueOrDefault(name) ?? FindAssemblyPath(baseDirectory, name);
                    if (path is null || !File.Exists(path))
                    {
                        warnings.Add($"Stage0 could not locate assembly {name}");
                        return;
                    }
                    var original = File.ReadAllBytes(path);
                    var bytes = Rewrite(name, original);
                    preloads.Add(new Stage0Image(name, bytes));
                }

                //Hook and ModLoader always come first: the rewritten entry point references them immediately.
                AddPreload("NacreCraft.Hook", hookPath);
                AddPreload("NacreCraft.ModLoader", loaderPath);

                var entryPath = FindAssemblyPath(baseDirectory, entryAssemblyName);
                if (entryPath is null)
                {
                    errors.Add($"Stage0 could not locate entry assembly {entryAssemblyName}");
                    return null;
                }
                var entryBytes = Rewrite(entryAssemblyName, File.ReadAllBytes(entryPath));

                foreach (var name in targetSet.OrderBy(value => value, StringComparer.Ordinal))
                {
                    if (name == entryAssemblyName
                        || name is "NacreCraft.Hook" or "NacreCraft.ModLoader"
                        || ImmutableAssemblies.Contains(name, StringComparer.Ordinal))
                        continue;
                    AddPreload(name);
                }

                //Normal mods are loaded before their entrypoints run anyway; loading them here lets an injected entry or
                //loader method resolve its replacement class before the second ModBootstrap pass reaches mod preparation.
                foreach (var (name, path) in modPaths.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    if (name is "NacreCraft.Hook" or "NacreCraft.ModLoader"
                        || ImmutableAssemblies.Contains(name, StringComparer.Ordinal))
                        continue;
                    AddPreload(name, path);
                }

                //Read outcomes only after every rewritten image has gone through Rewrite; the engine records landing counts there.
                AppendOutcomeDiagnostics(hooksType, hooks, infos, warnings);

                var targetList = targetSet.OrderBy(value => value, StringComparer.Ordinal).ToArray();
                var rulesCount = 0;
                var rules = hooksType.GetProperty("Rules")?.GetValue(hooks) as IEnumerable;
                if (rules is not null)
                {
                    foreach (var rule in rules)
                    {
                        if (rule.GetType().GetProperty("PatchMode")?.GetValue(rule)?.ToString() == "ILRewrite")
                            rulesCount++;
                    }
                }
                infos.Insert(0, $"Stage0 prepared {targetList.Length} modifiable assemblies and {preloads.Count} load-time images ({rulesCount} ILRewrite rules)");

                return new CollectorResult
                {
                    EntryBytes = entryBytes,
                    Preloads = preloads,
                    TargetNames = targetList,
                    Infos = infos,
                    Warnings = warnings,
                    Errors = errors,
                };
            }
            finally
            {
                context.Unload();
            }
        }

        private static bool HasInjectionRules(object mods)
        {
            foreach (var mod in (IEnumerable)mods)
            {
                var manifest = mod.GetType().GetProperty("Manifest")?.GetValue(mod);
                if (manifest is not null)
                {
                    if (HasAny(manifest.GetType().GetProperty("Hooks")?.GetValue(manifest))
                        || HasAny(manifest.GetType().GetProperty("Mixins")?.GetValue(manifest)))
                        return true;
                }
                if (HasAny(mod.GetType().GetProperty("AnnotatedHooks")?.GetValue(mod))
                    || HasAny(mod.GetType().GetProperty("AnnotatedMixins")?.GetValue(mod)))
                    return true;
            }
            return false;
        }

        private static bool HasAny(object? value)
            => value is IEnumerable enumerable && enumerable.Cast<object?>().Any();

        private static void CopyStrings(object? source, List<string> destination)
        {
            if (source is not IEnumerable enumerable)
                return;
            foreach (var item in enumerable)
            {
                if (item is string text)
                    destination.Add(text);
            }
        }

        private static void AppendOutcomeDiagnostics(
            Type hooksType,
            object hooks,
            List<string> infos,
            List<string> warnings)
        {
            var outcomes = hooksType.GetProperty("Outcomes")?.GetValue(hooks) as IEnumerable;
            if (outcomes is null)
                return;

            var applied = 0;
            var total = 0;
            foreach (var outcome in outcomes)
            {
                var rule = outcome.GetType().GetProperty("Rule")?.GetValue(outcome);
                if (rule is null)
                    continue;
                if (rule.GetType().GetProperty("PatchMode")?.GetValue(rule)?.ToString() != "ILRewrite")
                    continue;
                total++;
                if (outcome.GetType().GetProperty("IsApplied")?.GetValue(outcome) is true)
                {
                    applied++;
                    continue;
                }

                var owner = outcome.GetType().GetProperty("SourceMod")?.GetValue(outcome) as string ?? "unknown";
                var kind = outcome.GetType().GetProperty("Kind")?.GetValue(outcome)?.ToString() ?? "Unknown";
                var matches = outcome.GetType().GetProperty("Matches")?.GetValue(outcome) ?? 0;
                var detail = outcome.GetType().GetProperty("Detail")?.GetValue(outcome) as string;
                var description = outcome.GetType().GetMethod("Describe")?.Invoke(outcome, null)?.ToString()
                    ?? rule.ToString();
                warnings.Add($"Mod injection not applied [{owner}] {description} reason={kind} matches={matches}");
                if (!string.IsNullOrEmpty(detail))
                    infos.Add($"Stage0 injection detail [{owner}] {description}: {detail}");
            }
            infos.Add($"Stage0 ILRewrite outcomes: {applied} of {total} rules landed");
        }
    }
}
