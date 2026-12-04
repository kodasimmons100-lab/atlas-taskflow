using System.Reflection;

namespace AtlasTaskFlow.Diagnostics;

/// <summary>The release version (from &lt;Version&gt; in the project file), shown in the footer and the startup log.</summary>
public static class AppInfo
{
    public static string Version { get; } =
        typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "dev";
}
