using System;

/// <summary>A command line that cannot be run, such as one with a syntax error</summary>
public class ShellException : Exception
{
    /// <summary>The exit status the shell reports for this error</summary>
    public int ExitStatus { get; }

    public ShellException(string message, int exitStatus) : base(message)
    {
        ExitStatus = exitStatus;
    }

    /// <summary>Creates the error for input the parser cannot understand</summary>
    public static ShellException Syntax(string message) => new ShellException($"syntax error: {message}", 2);
}
