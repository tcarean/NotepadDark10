namespace NotepadDark10.Cli;

/// <summary>
/// The command-line entry point. NotepadDark10 does nothing yet: it writes nothing and exits with
/// code 0 (R-001).
/// </summary>
internal static class Program
{
    /// <summary>Runs NotepadDark10 on the process's own console streams.</summary>
    /// <param name="args">The command-line arguments; none is read yet.</param>
    /// <returns>The exit code: 0 (R-001).</returns>
    private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    /// <summary>
    /// The whole program, testable: the acceptance tests call this with a StringWriter for each
    /// stream and compare what it wrote and what it returned.
    /// </summary>
    /// <param name="args">The command-line arguments, any number of them; none is read yet.</param>
    /// <param name="stdout">Standard output; nothing is written to it yet.</param>
    /// <param name="stderr">Standard error; nothing is written to it yet.</param>
    /// <returns>The exit code: 0, whatever the arguments (R-001).</returns>
    internal static int Run(string[] args, TextWriter stdout, TextWriter stderr) => 0;
}
