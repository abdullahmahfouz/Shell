public class ExitStatusTests : ShellFixture
{
    [Theory]
    [InlineData("true", 0)]
    [InlineData("false", 1)]
    [InlineData("sh -c 'exit 42'", 42)]
    [InlineData("no-such-cmd", 127)]
    [InlineData("cd nope", 1)]
    [InlineData("type no-such-cmd", 1)]
    [InlineData("false | true", 0)]
    [InlineData("true | sh -c 'exit 5'", 5)]
    [InlineData("echo x | no-such-cmd", 127)]
    [InlineData("history -w /dev/null/nope", 1)]
    public void Status_IsAvailableAfterwards(string input, int expected)
    {
        Capture(input);
        Assert.Equal($"{expected}\n", Capture("echo $?").Out);
        Assert.Equal("0\n", Capture("echo ${?}").Out);
    }

    [Theory]
    [InlineData("true && echo yes", "yes\n")]
    [InlineData("false && echo yes", "")]
    [InlineData("true || echo no", "")]
    [InlineData("false || echo no", "no\n")]
    [InlineData("false && echo yes || echo no", "no\n")]
    [InlineData("true || echo no && echo yes", "yes\n")]
    [InlineData("false || echo $?", "1\n")]
    [InlineData("echo a | false || echo b", "b\n")]
    public void Lists_DependOnThePreviousStatus(string input, string expected)
    {
        Assert.Equal(expected, Capture(input).Out);
    }

    [Theory]
    [InlineData("exit", 0)]
    [InlineData("exit 7", 7)]
    [InlineData("exit 256", 0)]
    [InlineData("exit -1", 255)]
    [InlineData("exit abc", 2)]
    [InlineData("false || exit", 1)]
    [InlineData("exit 3 && echo unreachable", 3)]
    public void Exit_EndsTheShellWithStatus(string input, int expected)
    {
        Assert.Equal("", Capture(input).Out);
        Assert.True(ShellState.ExitRequested);
        Assert.Equal(expected, ShellState.LastExitStatus);
    }

    [Fact]
    public void Exit_WithTooManyArguments_KeepsTheShellOpen()
    {
        Capture("exit 1 2");
        Assert.False(ShellState.ExitRequested);
        Assert.Equal(1, ShellState.LastExitStatus);
    }
}
