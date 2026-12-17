namespace NotepadDark10.ProcessTests;

/// <summary>Where the repository is at run time: the scripts the tests run are its own.</summary>
internal static class Repo
{
    /// <summary>
    /// The folder holding NotepadDark10.sln, found by walking up from the test binaries;
    /// the build output folder when there is none.
    /// </summary>
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "NotepadDark10.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? AppContext.BaseDirectory;
    }
}
