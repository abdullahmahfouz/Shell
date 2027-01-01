using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>Executes pipelines of commands with proper I/O redirection between processes</summary>
public static class PipelineRunner
{
    /// <summary>Executes a pipeline; builtins and external programs can appear at any stage</summary>
    /// <param name="commands">The commands of the pipeline, in order</param>
    /// <returns>The exit status of the last command</returns>
    public static int Execute(List<Command> commands)
    {
        var processes = new List<Process>();
        var copyTasks = new List<Task>();
        Stream? upstream = null;  // Output of the previous stage, null before the first one

        try
        {
            foreach (var command in commands.SkipLast(1))
            {
                if (ProcessRunner.IsExternal(command))
                {
                    var process = StartStage(command, pipeOutput: true);
                    upstream = process.StandardOutput.BaseStream;
                }
                else
                {
                    upstream?.Dispose();  // Builtins never read stdin
                    upstream = CaptureBuiltinOutput(command);
                }
            }

            var last = commands[^1];
            if (!ProcessRunner.IsExternal(last))
            {
                upstream?.Dispose();
                var status = BuiltinRunner.RunIsolated(last);
                processes.ForEach(process => process.WaitForExit());
                return status;
            }

            var lastProcess = StartStage(last, pipeOutput: false);
            lastProcess.WaitForExit();
            processes.ForEach(StopIfRunning);
            return lastProcess.ExitCode;
        }
        finally
        {
            Task.WaitAll(copyTasks.ToArray(), 1000);
            processes.ForEach(process => process.Dispose());
        }

        // Starts an external stage and feeds it the output of the previous one
        Process StartStage(Command command, bool pipeOutput)
        {
            var source = upstream;
            var process = ProcessRunner.Start(command, pipeInput: source != null, pipeOutput);
            processes.Add(process);

            if (source != null)
            {
                copyTasks.Add(Task.Run(() => CopyToInput(source, process)));
            }

            return process;
        }
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Copies the output of one stage to the stdin of the next</summary>
    private static void CopyToInput(Stream source, Process process)
    {
        try
        {
            // Closing the source tells a program that is still writing to stop
            using (source)
            using (var input = process.StandardInput.BaseStream)
            {
                source.CopyTo(input);
            }
        }
        catch (IOException)
        {
            // The reader exited early, as in "yes | head -1"
        }
    }

    /// <summary>Ends an earlier stage that outlives the last one, as in "tail -f log | head -1"</summary>
    private static void StopIfRunning(Process process)
    {
        if (!process.WaitForExit(100))
        {
            process.Kill();
            process.WaitForExit();
        }
    }

    /// <summary>Captures the stdout output of a builtin command</summary>
    private static Stream CaptureBuiltinOutput(Command command)
    {
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            BuiltinRunner.RunIsolated(command);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        return new MemoryStream(Encoding.UTF8.GetBytes(writer.ToString()));
    }
}
