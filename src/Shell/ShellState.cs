/// <summary>State shared between the prompt loop and the commands it runs</summary>
public static class ShellState
{
    /// <summary>Exit status of the last command, available as $?</summary>
    public static int LastExitStatus { get; set; }

    /// <summary>Set by the exit builtin to end the prompt loop</summary>
    public static bool ExitRequested { get; set; }
}
