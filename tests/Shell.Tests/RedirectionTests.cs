public class RedirectionTests : ShellFixture
{
    [Theory]
    [InlineData("echo hi > out.txt")]
    [InlineData("echo hi 1> out.txt")]
    [InlineData("echo hi 1>out.txt")]
    [InlineData("echo hi >out.txt")]
    [InlineData("echo hi>out.txt")]
    [InlineData("> out.txt echo hi")]
    public void Stdout_IsWrittenToFile(string input)
    {
        Assert.Equal("", Capture(input).Out);
        Assert.Equal("hi\n", Read("out.txt"));
    }

    [Fact]
    public void LastStageOfPipeline_WritesStdoutToFile()
    {
        Run("echo hi | tr a-z A-Z > up.txt");
        Assert.Equal("HI\n", Read("up.txt"));
    }

    [Fact]
    public void LastStageOfPipeline_AppendsStdoutToFile()
    {
        File.WriteAllText("up.txt", "first\n");
        Run("echo hi | tr a-z A-Z >> up.txt");
        Assert.Equal("first\nHI\n", Read("up.txt"));
    }

    [Fact]
    public void AnyStageOfPipeline_CanRedirectStderr()
    {
        Run("ls nope 2> first.txt | ls nope 2> second.txt");
        Assert.Contains("nope", Read("first.txt"));
        Assert.Contains("nope", Read("second.txt"));
    }

    [Fact]
    public void RedirectedStage_SendsNothingDownThePipe()
    {
        Run("echo hi > copy.txt | tr a-z A-Z > up.txt");
        Assert.Equal("hi\n", Read("copy.txt"));
        Assert.Equal("", Read("up.txt"));
    }

    [Fact]
    public void QuotedOperators_ArePlainArguments()
    {
        Assert.Equal("a > b.txt\n", Capture("echo 'a' '>' b.txt").Out);
        Assert.Equal("a 2>> b.txt\n", Capture("echo a \"2>>\" b.txt").Out);
        Assert.Equal("a > b.txt\n", Capture("echo a \\> b.txt").Out);
        Assert.False(File.Exists("b.txt"));
    }

    [Fact]
    public void FileNames_MayContainShellCharacters()
    {
        Run("ls > 'it'\"'\"'s $(touch pwned).txt'");
        Run("ls nope 2> 'err'\"'\"'s.txt'");
        Assert.True(File.Exists("it's $(touch pwned).txt"));
        Assert.Contains("nope", Read("err's.txt"));
        Assert.False(File.Exists("pwned"));
    }

    [Fact]
    public void AppendFlag_IsTrackedPerStream()
    {
        File.WriteAllText("out.txt", "old\n");
        File.WriteAllText("err.txt", "old\n");

        // stdout truncates while stderr appends, whichever comes last
        Run("ls nope 2>> err.txt > out.txt");
        Assert.Equal("", Read("out.txt"));
        Assert.StartsWith("old\n", Read("err.txt"));

        // and the other way round
        File.WriteAllText("out.txt", "old\n");
        Run("ls nope >> out.txt 2> err.txt");
        Assert.Equal("old\n", Read("out.txt"));
        Assert.DoesNotContain("old", Read("err.txt"));
    }

    [Fact]
    public void Input_IsReadFromFile()
    {
        File.WriteAllText("in.txt", "b\na\n");
        Run("sort < in.txt > out.txt");
        Run("sort <in.txt | tr a-z A-Z > piped.txt");
        Assert.Equal("a\nb\n", Read("out.txt"));
        Assert.Equal("A\nB\n", Read("piped.txt"));
    }

    [Fact]
    public void MissingFiles_FailTheCommand()
    {
        foreach (var input in new[] { "echo hi < nope", "echo hi > nope/out.txt" })
        {
            var (stdout, stderr) = Capture(input);
            Assert.Equal("", stdout);
            Assert.Contains("No such file or directory", stderr);
            Assert.Equal(1, ShellState.LastExitStatus);
        }

        Run("cat < nope");
        Assert.NotEqual(0, ShellState.LastExitStatus);
    }

    [Fact]
    public void RedirectionWithoutCommand_CreatesFile()
    {
        Run("> empty.txt");
        Assert.Equal("", Read("empty.txt"));
        Assert.Equal(0, ShellState.LastExitStatus);
    }

    [Fact]
    public void BothStreams_CanUseTheSameFile()
    {
        Run("echo hi >> log.txt 2>> log.txt");
        Assert.Equal("hi\n", Read("log.txt"));
    }
}
