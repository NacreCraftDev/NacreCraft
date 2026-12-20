namespace NacreCraft.Config;

//BuildInfo version and build stamps of the running assembly
//IncrementBuildNumber updates the two build constants in this file whenever the solution sources change. Keeping them in
//this tracked source file preserves the counter when obj is deleted and gives the next checkout the last committed value
public static class BuildInfo
{
    //GameVersion release version this build belongs to
    public const string GameVersion = "1.0";

    //BuildNumber increments once per source-changing build
    public const string BuildNumber = "455";

    //BuildDate compile time, yyyyMMddHHmmss
    public const string BuildDate = "20261220112749";

    //Display "version.build", the form the startup banner prints
    public static string Display => $"{GameVersion}.{BuildNumber}";
}
