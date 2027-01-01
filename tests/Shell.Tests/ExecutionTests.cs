public class ExecutionTests : ShellFixture
{
    [Fact]
    public void EmptyArguments_AreKept()
    {
        Run("printf '[%s]' a '' \"\" b > out.txt");
        Assert.Equal("[a][][][b]", Read("out.txt"));
    }

    [Theory]
    [InlineData("bash -c 'echo $0' > out.txt")]
    [InlineData("echo ignored | bash -c 'echo $0' > out.txt")]
    public void ExternalCommand_SeesItsNameAsTyped(string input)
    {
        // With no extra operands, bash reports its own argv[0] as $0
        Run(input);
        Assert.Equal("bash\n", Read("out.txt"));
    }

    [Fact]
    public void ExternalCommand_ReceivesArgumentsUnchanged()
    {
        Run("printf '%s\\n' \"it's\" '$(id)' '-n' 'a  b' > out.txt");
        Assert.Equal("it's\n$(id)\n-n\na  b\n", Read("out.txt"));
    }

    [Fact]
    public void Cd_ExpandsTilde()
    {
        Directory.CreateDirectory("folder");
        Environment.SetEnvironmentVariable("HOME", WorkDir);

        Run("cd ~/folder");
        Assert.Equal(Path.Combine(WorkDir, "folder"), Directory.GetCurrentDirectory());
        Run("cd ~");
        Assert.Equal(WorkDir, Directory.GetCurrentDirectory());
    }

    [Fact]
    public void LongPipeline_RunsBuiltinsInAnyPosition()
    {
        Run("echo hi | cat | tr a-z A-Z > first.txt");
        Run("printf x | echo middle | cat > middle.txt");

        Assert.Equal("HI\n", Read("first.txt"));
        Assert.Equal("middle\n", Read("middle.txt"));
        Assert.Equal("last\n", Capture("printf x | cat | echo last").Out);
    }

    [Fact]
    public void LongPipeline_CanStartWithHistory()
    {
        History.Add("marker-command");
        Run("history | cat | grep marker-command > out.txt");
        Assert.Contains("marker-command", Read("out.txt"));
    }

    [Fact]
    public void EscapedPipe_IsNotAnOperator()
    {
        Assert.Equal("a|b\n", Capture("echo a\\|b").Out);
    }

    [Fact]
    public void Script_CanBeRunByPath()
    {
        File.WriteAllText("script.sh", "#!/bin/sh\necho \"ran $1\"\n");
        File.SetUnixFileMode("script.sh", UnixFileMode.UserRead | UnixFileMode.UserExecute);
        Run("./script.sh ok > out.txt");
        Assert.Equal("ran ok\n", Read("out.txt"));
    }

    [Fact]
    public void Pipeline_StopsEndlessWriter()
    {
        Run("yes | head -2 > out.txt");
        Assert.Equal("y\ny\n", Read("out.txt"));
        Assert.Equal("done\n", Capture("yes | echo done").Out);
    }

    [Fact]
    public void WriterWithoutReader_IsStoppedSilently()
    {
        Run("sh -c 'kill -PIPE $$; echo survived' > out.txt");
        Run("yes 2> err.txt | head -1 > head.txt");
        Assert.Equal("", Read("out.txt"));
        Assert.Equal("", Read("err.txt"));
    }

    [Fact]
    public void Pipeline_PassesLargeBinaryDataUnchanged()
    {
        var data = new byte[300_000];
        new Random(1).NextBytes(data);
        File.WriteAllBytes("in.bin", data);

        Run("cat in.bin | cat | cat > out.bin");
        Assert.Equal(data, File.ReadAllBytes("out.bin"));
    }

    [Fact]
    public void BuiltinsInPipeline_DoNotAffectTheShell()
    {
        Run("cd / | cat");
        Run("exit 3 | cat");
        Assert.Equal(WorkDir, Directory.GetCurrentDirectory());
        Assert.False(ShellState.ExitRequested);
    }

    [Fact]
    public void Cat_IsNotABuiltin()
    {
        Assert.DoesNotContain("builtin", Capture("type cat").Out);
        File.WriteAllText("in.txt", "one\n");
        Run("cat -n in.txt > out.txt");  // the old built-in version had no options
        Assert.Contains("1", Read("out.txt"));
    }

    [Fact]
    public void UnknownCommand_ReportsOnStderr()
    {
        Assert.Equal("no-such-cmd: command not found\n", Capture("no-such-cmd").Err);
        Run("no-such-cmd 2> err.txt");
        Assert.Equal("no-such-cmd: command not found\n", Read("err.txt"));
    }
}
