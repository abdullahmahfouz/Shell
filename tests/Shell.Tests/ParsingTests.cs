public class ParsingTests : ShellFixture
{
    /// <summary>Parses a line holding a single command and expands it</summary>
    private static Command ParseOne(string input)
    {
        var pipeline = Assert.Single(CommandLineParser.Parse(input));
        return Expansion.Expand(Assert.Single(pipeline.Commands));
    }

    [Theory]
    [InlineData("cmd a   b", new[] { "a", "b" })]
    [InlineData("cmd 'a   b' c\\ d", new[] { "a   b", "c d" })]
    [InlineData("cmd a '' \"\"", new[] { "a", "", "" })]
    [InlineData("cmd a''b \"x\"'y'z", new[] { "ab", "xyz" })]
    [InlineData("cmd \"a\\\"b\\\\c\\n\" 'd\\e'", new[] { "a\"b\\c\\n", "d\\e" })]
    [InlineData("cmd '|' \"&&\" \\< '||'", new[] { "|", "&&", "<", "||" })]
    [InlineData("cmd http://x/?a=1&b=2", new[] { "http://x/?a=1&b=2" })]
    public void Words_AreSplitAndUnquoted(string input, string[] expected)
    {
        Assert.Equal(expected, ParseOne(input).Args);
    }

    [Theory]
    [InlineData("cmd > f", 1, RedirectionMode.Truncate)]
    [InlineData("cmd 1>f", 1, RedirectionMode.Truncate)]
    [InlineData("cmd >>f", 1, RedirectionMode.Append)]
    [InlineData("cmd 1>> f", 1, RedirectionMode.Append)]
    [InlineData("cmd 2>f", 2, RedirectionMode.Truncate)]
    [InlineData("cmd 2>> f", 2, RedirectionMode.Append)]
    [InlineData("cmd <f", 0, RedirectionMode.Read)]
    public void Redirections_AreRecognised(string input, int stream, RedirectionMode mode)
    {
        var command = ParseOne(input);
        Assert.Empty(command.Args);
        Assert.Equal(new Redirection(stream, mode, "f"), Assert.Single(command.Redirections));
    }

    [Fact]
    public void DigitInsideWord_IsNotPartOfTheOperator()
    {
        var command = ParseOne("cmd a2>f");
        Assert.Equal(new[] { "a2" }, command.Args);
        Assert.Equal(1, Assert.Single(command.Redirections).Stream);
    }

    [Fact]
    public void Operators_SplitTheLineIntoPipelines()
    {
        var pipelines = CommandLineParser.Parse("a|b && c||d");
        Assert.Equal(new[] { 2, 1, 1 }, pipelines.Select(p => p.Commands.Count));
        Assert.Equal(
            new[] { RunCondition.Always, RunCondition.AfterSuccess, RunCondition.AfterFailure },
            pipelines.Select(p => p.Condition));
    }

    [Fact]
    public void BlankInput_HasNoPipelines()
    {
        Assert.Empty(CommandLineParser.Parse(""));
        Assert.Empty(CommandLineParser.Parse(" \t "));
    }

    [Theory]
    [InlineData("| a")]
    [InlineData("a |")]
    [InlineData("a | | b")]
    [InlineData("a &&")]
    [InlineData("|| a")]
    [InlineData("a >")]
    [InlineData("a > | b")]
    [InlineData("a 2>&1")]
    [InlineData("a << b")]
    [InlineData("a ${")]
    [InlineData("a ${x-y}")]
    public void InvalidSyntax_IsReportedAndRunsNothing(string input)
    {
        Assert.Throws<ShellException>(() => CommandLineParser.Parse(input));

        var (stdout, stderr) = Capture($"echo ran && {input}");
        Assert.Equal("", stdout);
        Assert.StartsWith("syntax error", stderr);
        Assert.Equal(2, ShellState.LastExitStatus);
    }
}
