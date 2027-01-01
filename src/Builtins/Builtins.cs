using System;
using System.Collections.Generic;
using System.IO;

/// <summary>Implements shell built-in commands</summary>
public static class Builtins
{
    public static readonly HashSet<string> BuiltinCommands = new HashSet<string>
    {
        "exit", "echo", "type", "pwd", "cd", "history"
    };

    /// <summary>Checks if a command is a builtin</summary>
    /// <param name="command">The command name to check</param>
    /// <returns>True if the command is a builtin, false otherwise</returns>
    public static bool IsBuiltin(string command) => BuiltinCommands.Contains(command);

    //------------------------------------------------------------------------------------------------------

    /// <summary>Executes a builtin command</summary>
    /// <param name="command">The command to execute</param>
    /// <returns>The exit status: 0 for success, 127 if there is no such command</returns>
    public static int Execute(Command command)
    {
        switch (command.Name)
        {
            case "":
                return 0;  // Only redirections, as in "> file"

            case "exit":
                return HandleExit(command.Args);

            case "echo":
                HandleEcho(string.Join(" ", command.Args));
                return 0;

            case "type":
                return HandleType(command.Args);

            case "pwd":
                HandlePwd();
                return 0;

            case "cd":
                return Navigation.ChangeDir(command.Args);

            case "history":
                return History.Handle(command.Args);

            default:
                Console.Error.WriteLine($"{command.Name}: command not found");
                return 127;
        }
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Identifies if a command is builtin or external</summary>
    /// <param name="args">The command name to look up</param>
    /// <returns>0 if the command exists, otherwise 1</returns>
    public static int HandleType(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("type: missing operand");
            return 1;
        }

        var command = string.Join(" ", args);

        // Check if it's a builtin command
        if (BuiltinCommands.Contains(command))
        {
            Console.WriteLine($"{command} is a shell builtin");
            return 0;
        }

        // Search PATH for external command
        var foundPath = ProcessRunner.FindInPath(command);
        if (foundPath != null)
        {
            Console.WriteLine($"{command} is {foundPath}");
            return 0;
        }

        Console.WriteLine($"{command}: not found");
        return 1;
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Prints arguments to stdout</summary>
    /// <param name="content">The content to echo</param>
  
    public static void HandleEcho(string content)
    {
        Console.WriteLine(content);
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Prints the current working directory</summary>
    public static void HandlePwd()
    {
        Console.WriteLine(Navigation.GetCurrentDirectory());
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Asks the shell to exit, with the given status or that of the last command</summary>
    /// <param name="args">The optional exit status</param>
    /// <returns>The exit status</returns>
    public static int HandleExit(string[] args)
    {
        if (args.Length > 1 && long.TryParse(args[0], out _))
        {
            Console.Error.WriteLine("exit: too many arguments");
            return 1;
        }

        ShellState.ExitRequested = true;

        if (args.Length == 0)
            return ShellState.LastExitStatus;

        if (long.TryParse(args[0], out var status))
            return (int)(status & 0xFF);  // Exit statuses are a single byte

        Console.Error.WriteLine($"exit: {args[0]}: numeric argument required");
        return 2;
    }
}
