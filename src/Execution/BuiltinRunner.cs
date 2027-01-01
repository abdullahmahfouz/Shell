using System;
using System.Collections.Generic;
using System.IO;

/// <summary>Runs commands that need no external program, applying their redirections</summary>
public static class BuiltinRunner
{
    /// <summary>Runs a builtin in the shell itself</summary>
    /// <remarks>Also handles names that are not found, so "nope 2> err.txt" writes the error to the file</remarks>
    /// <param name="command">The command to run</param>
    /// <returns>The exit status</returns>
    public static int Run(Command command)
    {
        var originalOut = Console.Out;
        var originalErr = Console.Error;
        var files = new List<IDisposable>();

        try
        {
            foreach (var redirection in command.Redirections)
            {
                if (!TryApply(redirection, files))
                    return 1;
            }

            return Builtins.Execute(command);
        }
        finally
        {
            // Restore original streams
            Console.SetOut(originalOut);
            Console.SetError(originalErr);
            files.ForEach(file => file.Dispose());
        }
    }

    /// <summary>Runs a builtin as a pipeline stage, where cd and exit must not affect the shell</summary>
    /// <param name="command">The command to run</param>
    /// <returns>The exit status</returns>
    public static int RunIsolated(Command command)
    {
        var directory = Navigation.GetCurrentDirectory();

        try
        {
            return Run(command);
        }
        finally
        {
            ShellState.ExitRequested = false;
            if (Navigation.GetCurrentDirectory() != directory)
                Navigation.SetCurrentDirectory(directory);
        }
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Opens the file of a redirection and points the matching console stream at it</summary>
    /// <returns>False if the file could not be opened</returns>
    private static bool TryApply(Redirection redirection, List<IDisposable> files)
    {
        try
        {
            var stream = Open(redirection);
            files.Add(stream);

            // No builtin reads stdin, so an input file only has to exist
            if (redirection.Stream == 0)
                return true;

            var writer = new StreamWriter(stream) { AutoFlush = true };
            if (redirection.Stream == 1)
                Console.SetOut(writer);
            else
                Console.SetError(writer);

            return true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            Console.Error.WriteLine($"{redirection.Path}: No such file or directory");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"{redirection.Path}: {ex.Message}");
        }

        return false;
    }

    private static FileStream Open(Redirection redirection) => redirection.Mode switch
    {
        // FileShare.ReadWrite lets one command name the same file twice, as in "> log 2> log"
        RedirectionMode.Read => new FileStream(redirection.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite),
        RedirectionMode.Append => new FileStream(redirection.Path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite),
        _ => new FileStream(redirection.Path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)
    };
}
