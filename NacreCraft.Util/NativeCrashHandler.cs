using System.Runtime.InteropServices;
using System.Text;
using NacreCraft.Config;
using NacreCraft.Logging;

namespace NacreCraft.Util;

//NativeCrashHandler installs the native crash report path
//
//A hardware fault ends the process before managed code can run, so the native layer writes the report. It only needs
//the directory reports belong in; stack overflow is not registered here because the runtime's own stack guard owns
//that path, and a second handler would only compete with it.
public static class NativeCrashHandler
{
    //LibraryName file the native layer builds into, without extension
    private const string LibraryName = "nacrecraft_native";

    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int ncn_install_crash_handler(byte[] reportDirectory, UIntPtr length);

    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void ncn_set_product_info(byte[] line, UIntPtr length);

    private static bool _installed;

    /// <summary>
    /// Register hands the report directory to the native layer and installs its fault handler
    /// Returns whether the layer was present and accepted it; a missing layer only costs the native report
    /// </summary>
    public static bool Register()
    {
        if (_installed) return true;

        try
        {
            var directory = Encoding.UTF8.GetBytes(CrashHandler.CrashReportsDir);
            var result = ncn_install_crash_handler(directory, (UIntPtr)directory.Length);
            if (result != 0)
            {
                Log.Warning($"The native layer refused the crash report directory, code {result}");
                return false;
            }

            _installed = true;
            ReportProductInfo();
            Log.Info("The native crash report handler is in place");
            return true;
        }
        catch (DllNotFoundException)
        {
            //Not loaded, which is the normal case when profiling was never enabled for this run
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            Log.Warning("The native layer is present but has no crash handler entry point");
            return false;
        }
    }

    //Installed reports whether the native crash report path was taken
    public static bool Installed => _installed;

    //ReportProductInfo hands the build identity to the native layer, so its crash reports carry the same version text
    private static void ReportProductInfo()
    {
        try
        {
            var line = Encoding.UTF8.GetBytes(
                $"NacreCraft {SharedConstants.Version} (release {BuildInfo.GameVersion}, build {BuildInfo.BuildNumber})");
            ncn_set_product_info(line, (UIntPtr)line.Length);
        }
        catch (EntryPointNotFoundException)
        {
        }
        catch (DllNotFoundException)
        {
        }
    }
}
