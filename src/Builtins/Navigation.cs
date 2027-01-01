using System;
using System.IO;

/// <summary>Handles directory navigation for cd and pwd commands</summary>
public class Navigation
{
    /// <summary>Changes the current working directory</summary>
    /// <param name="args">Directory path to change to, or empty for home directory</param>
    /// <returns>0 if the directory changed, otherwise 1</returns>
    public static int ChangeDir(string[] args)
    {
        // No arguments: go to home directory
        var path = args.Length == 0 ? Environment.GetEnvironmentVariable("HOME") : args[0];
        if (path == null)
        {
            Console.Error.WriteLine("cd: HOME not set");
            return 1;
        }

        // Change directory with error handling
        try
        {
            SetCurrentDirectory(path);
            return 0;
        }
        catch (DirectoryNotFoundException)
        {
            Console.Error.WriteLine($"cd: {path}: No such file or directory");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"cd: {path}: {ex.Message}");
        }

        return 1;
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Returns the current working directory</summary>
    /// <returns>The absolute path of the current directory</returns>
    public static string GetCurrentDirectory() => Directory.GetCurrentDirectory();

    /// <summary>Changes the current directory and keeps $PWD in step with it</summary>
    /// <param name="path">The directory to change to</param>
    public static void SetCurrentDirectory(string path)
    {
        Directory.SetCurrentDirectory(path);
        Environment.SetEnvironmentVariable("PWD", GetCurrentDirectory());
    }
}
