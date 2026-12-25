using System.Runtime.Loader;
using NacreCraft.Boot;
using NacreCraft.Logging;

namespace NacreCraft.ModLoader;

//ModBootstrap: mod bootstrap entry point
//Must be hooked at the very start of every executable entry; kernel assemblies resolve on demand, and once they come in there is no chance to rewrite
//The pipeline is: single static scan, manifest v2 validation, dependency solve, rule assembly and preload, then prepare
//every mod and invoke the loader-owned phases; the mod set freezes once that is done
public static class ModBootstrap
{
    //Run: statically scans the mods directory, solves dependencies, assembles injection rules, then initializes mods
    //When modsFolder is null it uses mods under the program root
    public static ModBootstrapResult Run(ModEnvironment environment, string? modsFolder = null)
    {
        var folder = modsFolder ?? Path.Combine(AppPaths.BaseDirectory, "mods");

        //S1/S2: one scan pass produces the metadata and validates the manifest v2 contract;
        //the scan never loads an assembly, so a rejected mod never reaches the process
        var problems = new List<string>();
        var warnings = new List<string>();
        var scanned = ModScanner.ScanAll(folder, problems, warnings);
        LogNew(problems, 0);
        LogNew(warnings, 0);

        //S3: the dependency solve; a missing dependency, an unmet version and a breaks hit each skip
        //the declaring mod with a named line, and the loader's own version answers to nc-loader
        var scannedCount = problems.Count;
        var solved = ModDependencies.Solve(scanned, environment, problems);
        LogNew(problems, scannedCount);

        //Embedded dependency resolution must precede assembly; assembly resolves replacement classes, and at that moment the dependencies they reference must be available
        ModLibs.Register(solved.Mods);

        var stage0Preapplied = Stage0Bootstrap.ILRewritePreapplied;
        var kernelNames = CollectKernelAssemblies();
        //After stage0 the complete modifiable set, including the loader chain and the entry assembly, participates in
        //the metadata type index so runtime-injection rules can still name those types.
        if (stage0Preapplied && Stage0Bootstrap.Stage0Targets is { Length: > 0 } stage0Targets)
            kernelNames = stage0Targets.ToList();
        var hooks = ModHooks.Build(solved.Mods, kernelNames, environment, stage0Preapplied);

        //ReJIT can only be switched on at process start, and that restart belongs to the native layer's own guard: by the
        //time this runs the profiler is either attached or it never will be, so nothing is started from here
        //A runtime rule that cannot be committed is reported as a warning by ApplyRuntimeInjects below

        if (!stage0Preapplied && (hooks.TargetAssemblies.Count > 0 || hooks.RuntimeTargets.Count > 0))
        {
            //Mod assemblies also pass through the rewriter; mod-into-mod injection happens at the moment they are loaded
            ModAssemblies.Rewriter = hooks.Rewrite;
            EmbeddedAssemblyLoader.SetRewriter(hooks.Rewrite);
            //Replacements come up first so the injected one can be rewritten when its turn comes
            hooks.PreloadReplacers();
            PreloadTargets(hooks, kernelNames);
            //Runtime injection requires the target to be in the process, so it runs after kernel preloading
            hooks.ApplyRuntimeInjects();
        }
        else if (stage0Preapplied && hooks.RuntimeTargets.Count > 0)
        {
            //Load-time rules and mixins already landed in the stage0 images; only the ReJIT batch remains.
            hooks.ApplyRuntimeInjects();
        }

        //Problems from every phase are collected as they are reported, so the window at the end and the log say the same
        //thing; a rule that never landed is exactly what the developer needs in front of them
        var reportIndex = problems.Count;

        //Problems accumulated during assembly and preloading are reported together here
        foreach (var error in hooks.Errors)
        {
            var line = $"Mod injection rule error {error}";
            problems.Add(line);
            Log.Warning(line);
        }

        //A collision at an injection point is not an error, just the later rule silently not applying, which no one would know about if not reported
        foreach (var warning in hooks.Warnings)
        {
            var line = $"Mod injection conflict {warning}";
            problems.Add(line);
            Log.Warning(line);
        }

        if (stage0Preapplied)
        {
            var runtime = hooks.RuntimeTargets.Count > 0
                ? $" runtime {string.Join(",", hooks.RuntimeTargets)}"
                : string.Empty;
            Log.Info($"Mod scan finished: {scanned.Count} found, {solved.EnvSkipped.Count} environment skipped, " +
                     $"{solved.SolverSkipped.Count} dependency skipped, staging rules already applied by stage0{runtime}");
        }
        else if (hooks.TargetAssemblies.Count == 0 && hooks.RuntimeTargets.Count == 0)
        {
            Log.Info($"Mod scan finished: {scanned.Count} found, {solved.EnvSkipped.Count} environment skipped, " +
                     $"{solved.SolverSkipped.Count} dependency skipped, no injection rules");
        }
        else
        {
            Log.Info($"Mod scan finished: {scanned.Count} found, {solved.EnvSkipped.Count} environment skipped, " +
                     $"{solved.SolverSkipped.Count} dependency skipped, injection targets {string.Join(",", hooks.TargetAssemblies)}" +
                     $" runtime {string.Join(",", hooks.RuntimeTargets)}");
        }

        //Initialization must come after preloading; if a mod touches a kernel type in Init it triggers resolution
        //At that point the target assembly is already the rewritten version; the reverse would pull in the unrewritten one
        var manager = new ModManager();
        //The error event has no other subscriber, so a fault that only reaches it would be lost altogether; it is taken
        //here and lands in the log and the window along with everything else
        manager.OnError += (message, exception) =>
        {
            var line = $"Mod load error {message}: {exception.Message}";
            problems.Add(line);
            Log.Warning(line);
        };
        manager.Init(folder);

        //The host access point registers before any mod code runs, so NcLoader answers during preLaunch and main
        //instead of only after the whole load, which is what the v1 binding order gave
        ModHost.Bind(manager, folder, environment, DebugModeRequested());

        //S5/S6: prepare every mod assembly, then run preLaunch for all mods and main for all mods, in dependency order
        var load = manager.LoadAllModsAsync(solved, environment).GetAwaiter().GetResult();

        foreach (var error in load.Errors)
        {
            var line = $"Mod init error {error}";
            problems.Add(line);
            Log.Warning(line);
        }

        Log.Info($"Mod init finished: {load.Loaded.Count} loaded, {load.Skipped.Count} skipped");

        //The native crash report cannot see the managed mod set, so it is handed over while the list is still in hand
        //A build without the loader never reaches this line, and the assembly list remains the only source there
        NativeModSnapshot.Publish(manager.GetAllMods(), load.Loaded.Count, load.Skipped.Count);

        //R1: per-rule results, printed once rewriting has run for both kernel and mod assemblies
        //A rule that never landed gets a line each so it can be pointed at; the ones that landed are only counted, since a
        //large mod set would otherwise flood the log with one line per rule on every start
        var landed = 0;
        foreach (var outcome in hooks.Outcomes)
        {
            if (outcome.IsApplied)
            {
                landed++;
                continue;
            }

            var reason = $"[{outcome.SourceMod ?? "unknown"}] {outcome.Rule} reason={outcome.Kind} matches={outcome.Matches}";
            Log.Warning($"Mod injection not applied {reason}");
            if (outcome.Detail is { Length: > 0 } detail)
                Log.Debug($"Mod injection detail {outcome.SourceMod ?? "unknown"}: {detail}");
            //Under debug a rule that never landed joins the window alongside the load failures, which is where a mod author
            //is already looking. A normal launch only interrupts for a failed load: one stale rule would otherwise put a
            //dialog in front of every single start
            if (DebugModeRequested())
                problems.Add($"Mod injection not applied {reason}");
        }
        Log.Info($"Mod injection outcomes: {landed} of {hooks.Rules.Count} rules landed");

        //The problems are handed back instead of drawn here: the window needs the language table, which belongs to the
        //kernel, and loading any kernel assembly at this point would close the injection window for the rest of the mods
        return new ModBootstrapResult
        {
            Hooks = hooks,
            Manager = manager,
            Load = load,
            Problems = problems,
        };
    }

    //LogNew: logs the lines appended to a shared problem list since a previous checkpoint
    private static void LogNew(List<string> lines, int from)
    {
        for (var index = from; index < lines.Count; index++)
            Log.Warning(lines[index]);
    }

    //DebugModeRequested reports the --debug flag, the same spelling the launcher declares as a kernel flag
    //Read off the command line because the flag is not carried down into this layer
    public static bool DebugModeRequested()
    {
        var args = Environment.GetCommandLineArgs();
        return Array.IndexOf(args, "--debug") >= 0;
    }

    //CollectKernelAssemblies: the injectable assembly names
    //Kernel sub-libraries plus managed libraries that are not the immutable boot layer (Boot and Logging): the main
    //aggregate, Hook, ModLoader, the modern start assemblies and any combined Loader when present. Stage0 handles the
    //ones already loaded at entry time; this list is also the metadata type index for runtime-injection rules.
    public static List<string> CollectKernelAssemblies()
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void Add(string name)
        {
            //The boot layer is the host itself and stays immutable
            if (name is "NacreCraft.Boot" or "NacreCraft.Logging")
                return;
            if (seen.Add(name))
                names.Add(name);
        }

        foreach (var name in EmbeddedAssemblyLoader.ListKernelAssemblies())
            Add(name);

        foreach (var directory in new[]
                 {
                     Path.Combine(AppPaths.BaseDirectory, EmbeddedAssemblyLoader.LibsDirectoryName),
                     AppPaths.BaseDirectory,
                 })
        {
            if (!Directory.Exists(directory))
                continue;
            foreach (var path in Directory.EnumerateFiles(directory, "*.dll", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith("NacreCraft", StringComparison.Ordinal))
                    Add(name);
            }
        }

        var entry = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name;
        if (!string.IsNullOrEmpty(entry))
            Add(entry);
        return names;
    }

    //PreloadTargets: loads the rewritten kernel target assemblies into Default ahead of time
    //The resolution callback can rewrite too, but it fires on demand; preloading does it in one step without depending on timing
    //Mod targets do not go through here; they are rewritten by ModAssemblies.Load at the moment of loading
    //An assembly already in Default cannot be rewritten, so the only option is to warn that this injection missed its window
    private static void PreloadTargets(ModHooks hooks, List<string> kernelNames)
    {
        var kernel = new HashSet<string>(kernelNames, StringComparer.Ordinal);
        var loadContext = AssemblyLoadContext.GetLoadContext(typeof(ModBootstrap).Assembly) ?? AssemblyLoadContext.Default;
        foreach (var name in hooks.TargetAssemblies)
        {
            if (!kernel.Contains(name))
                continue;

            if (loadContext.Assemblies.Any(a => a.GetName().Name == name))
            {
                Log.Warning($"Assembly {name} was already loaded early, its injection rules are too late");
                continue;
            }

            var bytes = EmbeddedAssemblyLoader.ReadAssemblyBytes(name);
            if (bytes is null)
            {
                Log.Warning($"Assembly {name} is neither embedded nor in the kernel directory, injection rules have nowhere to apply");
                continue;
            }

            bytes = hooks.Rewrite(name, bytes);
            loadContext.LoadFromStream(new MemoryStream(bytes));
            Log.Info($"Rewrote and preloaded assembly {name}");
        }
    }

    //ReadKernelAssembly: gets the raw bytes of a kernel assembly
    //Embedded resources first with the kernel directory as fallback; returns null when neither has it
    public static byte[]? ReadKernelAssembly(string assemblyName)
        => EmbeddedAssemblyLoader.ReadAssemblyBytes(assemblyName);
}

//ModBootstrapResult: the bootstrap output
//Hooks: the injection assembly result, for querying target assemblies and rule errors
//Manager: the mod manager, used later to query mod status and to call ShutdownAsync on exit
//Load: the statistics of this load
public sealed class ModBootstrapResult
{
    public required ModHooks Hooks { get; init; }
    public required ModManager Manager { get; init; }
    public required LoadResult Load { get; init; }
    //Problems the host turns into the failure window once the kernel has installed its language table
    public required IReadOnlyList<string> Problems { get; init; }
}
