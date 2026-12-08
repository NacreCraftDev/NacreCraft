using System.Runtime.InteropServices;
using System.Text;
using NacreCraft.Logging;

namespace NacreCraft.ModLoader;

//NativeModSnapshot hands the loaded mod list to the native crash report
//
//The native layer keeps one fixed buffer and copies it into the next hardware-fault report, so a crash can be read
//against the exact mod set that produced it. The call is optional: without the profiler the export is absent, and the
//only cost is a report without the mod section.
internal static class NativeModSnapshot
{
    private const string LibraryName = "nacrecraft_native";

    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int ncn_set_mod_snapshot(byte[] text, UIntPtr length);

    //Publish formats the solved mod set once and hands it over
    //The per-mod status is the finer answer than the two counts, so both are kept: the summary first, one line per mod after
    public static void Publish(IReadOnlyList<ModInfo> mods, int loaded, int skipped)
    {
        var text = new StringBuilder();
        text.Append("mods: ").Append(mods.Count).Append(" total, ").Append(loaded).Append(" loaded, ")
            .Append(skipped).Append(" skipped\n");

        foreach (var mod in mods)
        {
            text.Append(mod.Id).Append(' ').Append(mod.Version).Append(' ').Append(mod.Status);
            if (!string.IsNullOrEmpty(mod.AssemblyPath))
                text.Append(' ').Append(mod.AssemblyPath);
            text.Append('\n');
        }

        try
        {
            var bytes = Encoding.UTF8.GetBytes(text.ToString());
            if (ncn_set_mod_snapshot(bytes, (UIntPtr)bytes.Length) == 0)
                Log.Info($"Mod snapshot handed to the native crash report: {mods.Count} mods");
        }
        catch (DllNotFoundException)
        {
            //No profiler in this process, so there is no report to enrich
        }
        catch (EntryPointNotFoundException)
        {
            //An older native layer without the export; the report simply has no mod section
        }
    }
}
