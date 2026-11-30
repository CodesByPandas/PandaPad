namespace PandaPad.Services;

/// <summary>Which kind of build this is.</summary>
public static class BuildInfo
{
    /// <summary>
    /// Built from source (or in Visual Studio) rather than downloaded as the official release
    /// (built with -p:OfficialBuild=true by the Release publish profiles). Only the official
    /// release updates itself from GitHub; a build from source is updated with git.
    /// </summary>
    public static bool IsSourceBuild =>
#if OFFICIAL_BUILD
        false;
#else
        true;
#endif
}
