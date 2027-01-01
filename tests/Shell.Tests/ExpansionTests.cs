public class ExpansionTests : ShellFixture
{
    public ExpansionTests()
    {
        Environment.SetEnvironmentVariable("HOME", "/home/me");
        Environment.SetEnvironmentVariable("SHELL_TEST_VAR", "two  words");
        Environment.SetEnvironmentVariable("SHELL_TEST_UNSET", null);
    }

    [Theory]
    [InlineData("$SHELL_TEST_VAR", new[] { "two", "words" })]
    [InlineData("\"$SHELL_TEST_VAR\"", new[] { "two  words" })]
    [InlineData("a${SHELL_TEST_VAR}b", new[] { "atwo", "wordsb" })]
    [InlineData("\"a${SHELL_TEST_VAR}b\"", new[] { "atwo  wordsb" })]
    [InlineData("'$SHELL_TEST_VAR' \\$HOME \"\\$HOME\"", new[] { "$SHELL_TEST_VAR", "$HOME", "$HOME" })]
    [InlineData("$SHELL_TEST_UNSET \"$SHELL_TEST_UNSET\" x$SHELL_TEST_UNSET", new[] { "", "x" })]
    [InlineData("$ a$ $5 \"$\"", new[] { "$", "a$", "$5", "$" })]
    [InlineData("~ ~/x a~ '~' \\~/x \"~/x\" ~me", new[] { "/home/me", "/home/me/x", "a~", "~", "~/x", "~/x", "~me" })]
    public void Words_AreExpanded(string input, string[] expected)
    {
        var command = CommandLineParser.Parse("cmd " + input)[0].Commands[0];
        Assert.Equal(expected, Expansion.Expand(command).Args);
    }

    [Fact]
    public void VariableValues_AreNotParsedAsOperators()
    {
        Environment.SetEnvironmentVariable("SHELL_TEST_VAR", "> pwned | $HOME '");
        Assert.Equal("> pwned | $HOME '\n", Capture("echo $SHELL_TEST_VAR").Out);
        Assert.False(File.Exists("pwned"));
    }

    [Fact]
    public void Variables_WorkInCommandAndFileNames()
    {
        Environment.SetEnvironmentVariable("SHELL_TEST_VAR", "echo");
        Run("$SHELL_TEST_VAR hi > $SHELL_TEST_VAR.txt");
        Assert.Equal("hi\n", Read("echo.txt"));
    }

    [Fact]
    public void RedirectionToSeveralWords_IsAnError()
    {
        Assert.Equal("ambiguous redirect\n", Capture("echo hi > $SHELL_TEST_VAR").Err);
        Assert.Equal(1, ShellState.LastExitStatus);
        Assert.Equal("next\n", Capture("echo hi > $SHELL_TEST_VAR || echo next").Out);
    }

    [Fact]
    public void Pwd_FollowsCd()
    {
        Directory.CreateDirectory("sub");
        Assert.Equal($"{WorkDir}/sub\n", Capture("cd sub && echo $PWD").Out);
    }
}
