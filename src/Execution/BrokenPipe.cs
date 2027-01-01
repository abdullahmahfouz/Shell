using System;
using System.Reflection;
using System.Runtime.InteropServices;

/// <summary>Makes programs started by the shell stop quietly when nobody reads their output</summary>
/// <remarks>
/// Writing to a closed pipe raises SIGPIPE, which normally ends the program. .NET ignores the signal,
/// and started programs inherit that, so "yes | head -1" would print a "Broken pipe" error instead.
/// A signal that has a handler is reset to its default in a new program, and the shell still survives
/// it, so giving SIGPIPE a handler that does nothing fixes both sides. PosixSignalRegistration
/// accepts SIGPIPE but leaves it ignored, hence the direct call to libc.
/// </remarks>
public static class BrokenPipe
{
    private const int SigPipe = 13;
    private static bool isHandled;

    /// <summary>Replaces the ignored SIGPIPE with a handler that does nothing</summary>
    public static void StopIgnoring()
    {
        if (isHandled)
            return;

        // Any libc function that takes an int and has no side effects can serve as the handler
        var libc = NativeLibrary.Load("libc", Assembly.GetExecutingAssembly(), null);
        SetSignalHandler(SigPipe, NativeLibrary.GetExport(libc, "abs"));
        isHandled = true;
    }

    [DllImport("libc", EntryPoint = "signal")]
    private static extern IntPtr SetSignalHandler(int signal, IntPtr handler);
}
