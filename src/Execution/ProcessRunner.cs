using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

/// <summary>Handles finding and executing external programs from the PATH environment variable</summary>
public class ProcessRunner
{
    /// <summary>Searches for a command in the PATH environment variable directories</summary>
    /// <param name="command">The command name to search for</param>
    /// <returns>The full path to the executable if found, otherwise null</returns>
    public static string? FindInPath(string command)
    {
        // A name with a slash is a path, not something to search for
        if (command.Contains('/'))
            return File.Exists(command) && IsExecutable(command) ? command : null;

        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (pathEnv == null)
            return null;

        // Split PATH into individual directories (using ':' on Unix, ';' on Windows)
        var directories = pathEnv.Split(Path.PathSeparator);
        
        foreach (var dir in directories)
        {
            var fullPath = Path.Combine(dir, command);
            
            // Check if file exists and has execute permissions
            if (File.Exists(fullPath) && IsExecutable(fullPath))
                return fullPath;
        }

        return null;
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Checks if a file has execute permissions on Unix-like systems</summary>
    /// <param name="path">The path to the file to check</param>
    /// <returns>True if the file has any execute permission bit set, false otherwise</returns>
    public static bool IsExecutable(string path)
    {
        try
        {
            var unixFileMode = File.GetUnixFileMode(path);
            
            // Check if any execute permission is set (user, group, or other)
            return (unixFileMode & UnixFileMode.UserExecute) != 0 ||
                   (unixFileMode & UnixFileMode.GroupExecute) != 0 ||
                   (unixFileMode & UnixFileMode.OtherExecute) != 0;
        }
        catch
        {
            return false;
        }
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Checks if a command has to be started as a separate program</summary>
    /// <param name="command">The command to check</param>
    /// <returns>True if it is not a builtin and the program exists</returns>
    public static bool IsExternal(Command command)
    {
        return !Builtins.IsBuiltin(command.Name) && FindInPath(command.Name) != null;
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Runs an external program and waits for it to finish</summary>
    /// <param name="command">The command to run</param>
    /// <returns>The exit status of the program</returns>
    public static int Run(Command command)
    {
        using var process = Start(command);
        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>Starts an external program through /bin/sh, which opens the redirected files</summary>
    /// <remarks>
    /// The program must see the name the user typed as argv[0], not the full path, and .NET cannot
    /// set argv[0] directly. "exec -a" can, but dash (/bin/sh on Debian and Ubuntu) lacks it. Plain
    /// "exec name" works in every POSIX shell: it searches PATH and passes the name on unchanged.
    /// The name and arguments are passed as "$@", so the shell never interprets them.
    /// </remarks>
    /// <param name="command">The command to start</param>
    /// <param name="pipeInput">True to write to the program through StandardInput</param>
    /// <param name="pipeOutput">True to read from the program through StandardOutput</param>
    public static Process Start(Command command, bool pipeInput = false, bool pipeOutput = false)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "/bin/sh",
            UseShellExecute = false,
            RedirectStandardInput = pipeInput,
            RedirectStandardOutput = pipeOutput
        };

        var script = "exec \"$@\"" + string.Concat(command.Redirections.Select(ToShellSyntax));

        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add(script);
        startInfo.ArgumentList.Add("shell");  // $0, used in the error when a redirected file cannot be opened
        startInfo.ArgumentList.Add(command.Name);
        foreach (var arg in command.Args)
            startInfo.ArgumentList.Add(arg);

        BrokenPipe.StopIgnoring();
        return Process.Start(startInfo)!;
    }

    /// <summary>Writes a redirection in sh syntax, with the file name safely quoted</summary>
    private static string ToShellSyntax(Redirection redirection)
    {
        var op = redirection.Mode switch
        {
            RedirectionMode.Read => "<",
            RedirectionMode.Append => ">>",
            _ => ">"
        };

        // Inside single quotes only ' itself is special: close, add an escaped one, reopen
        var path = redirection.Path.Replace("'", "'\\''");
        return $" {redirection.Stream}{op} '{path}'";
    }
}
