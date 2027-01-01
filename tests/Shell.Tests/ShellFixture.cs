// Commands change process-wide state (current directory, environment, Console streams),
// so tests must not run at the same time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

/// <summary>Gives each test an empty working directory and restores process state afterwards</summary>
public abstract class ShellFixture : IDisposable
{
    private readonly string originalDirectory = Directory.GetCurrentDirectory();
    private readonly string? originalHome = Environment.GetEnvironmentVariable("HOME");
    private readonly string? originalPwd = Environment.GetEnvironmentVariable("PWD");

    protected string WorkDir { get; }

    protected ShellFixture()
    {
        var path = Directory.CreateTempSubdirectory("shell-tests-").FullName;
        Directory.SetCurrentDirectory(path);
        WorkDir = Directory.GetCurrentDirectory();  // resolves the /var symlink on macOS
        ShellState.LastExitStatus = 0;
        ShellState.ExitRequested = false;
    }

    public void Dispose()
    {
        Directory.SetCurrentDirectory(originalDirectory);
        Environment.SetEnvironmentVariable("HOME", originalHome);
        Environment.SetEnvironmentVariable("PWD", originalPwd);
        Directory.Delete(WorkDir, recursive: true);
    }

    /// <summary>Runs one line of shell input</summary>
    protected static void Run(string input) => ProcessCommands.ProcessCommand(input);

    /// <summary>Runs one line and returns what the shell itself printed (not external programs)</summary>
    protected static (string Out, string Err) Capture(string input)
    {
        var originalOut = Console.Out;
        var originalErr = Console.Error;
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        Console.SetOut(stdout);
        Console.SetError(stderr);

        try
        {
            Run(input);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalErr);
        }

        return (stdout.ToString(), stderr.ToString());
    }

    protected static string Read(string path) => File.ReadAllText(path);
}
