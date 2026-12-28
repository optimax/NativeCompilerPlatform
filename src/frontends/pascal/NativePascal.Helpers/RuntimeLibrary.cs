// Where the Native Pascal run-time library's units are (TO-DO-PAS "Start the Project"): the folder NATIVE_PASCAL_RTL names,
// else rtl beside this assembly (the build copies Units there), else this project's Units folder above it, for a build tree.
namespace NativePascal.Helpers;

public static class RuntimeLibrary
{
    /// <summary>The environment variable that names the run-time library's folder, in place of the one beside the compiler.</summary>
    public const string FolderVariable = "NATIVE_PASCAL_RTL";

    /// <summary>The run-time library's folder, or null where none is found.</summary>
    public static string? Folder => FindFolder();

    /// <summary>The path of a unit's source in the run-time library (<c>System</c> is <c>System.pas</c>), or null where it has none.</summary>
    public static string? UnitPath(string unitName)
    {
        var folder = FindFolder();
        if (folder is null) return null;
        var path = Path.Combine(folder, unitName + ".pas");
        return File.Exists(path) ? path : null;
    }

    static string? FindFolder()
    {
        var named = Environment.GetEnvironmentVariable(FolderVariable);
        if (!string.IsNullOrEmpty(named)) return Directory.Exists(named) ? named : null;
        var beside = Path.Combine(AppContext.BaseDirectory, "rtl");
        if (File.Exists(Path.Combine(beside, "System.pas"))) return beside;
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var units = Path.Combine(folder.FullName, "src", "frontends", "pascal", "NativePascal.Helpers", "Units");
            if (File.Exists(Path.Combine(units, "System.pas"))) return units;
        }
        return null;
    }
}
