using NotepadDark10.Cli;
using Xunit;

namespace NotepadDark10.Tests;

/// <summary>
/// Black-box tests: arguments in, text and exit code out. They know nothing about Core's
/// types, so they survive a rewrite of the implementation unchanged. This is the part of
/// the test suite that makes a rebuild on another model or platform checkable.
/// </summary>
public class AcceptanceTests
{
    [Fact]
    public void R001_NoArguments_WritesNothing_Exit0()
    {
        (int code, string stdout, string stderr) = RunCli();
        Assert.Equal(0, code);
        Assert.Equal(string.Empty, stdout);
        Assert.Equal(string.Empty, stderr);
    }

    [Fact]
    public void R001_ThreeArguments_WritesNothing_Exit0()
    {
        (int code, string stdout, string stderr) = RunCli("one", "--two", "3");
        Assert.Equal(0, code);
        Assert.Equal(string.Empty, stdout);
        Assert.Equal(string.Empty, stderr);
    }

    private static (int Code, string Stdout, string Stderr) RunCli(params string[] args)
    {
        using StringWriter stdout = new();
        using StringWriter stderr = new();
        int code = Program.Run(args, stdout, stderr);
        return (code, stdout.ToString(), stderr.ToString());
    }
}
