using System;
using System.ComponentModel;
using System.Linq;

/// <summary>Runs a command line: parses it, then hands each pipeline to the right runner</summary>

public class ProcessCommands
{
    /// <summary>Processes a command line input and records its exit status</summary>
    /// <param name="input">The raw command line input</param>
    public static void ProcessCommand(string input)
    {
        try
        {
            foreach (var pipeline in CommandLineParser.Parse(input))
            {
                if (!ShouldRun(pipeline.Condition))
                    continue;

                ShellState.LastExitStatus = RunPipeline(pipeline);

                if (ShellState.ExitRequested)
                    return;
            }
        }
        catch (ShellException ex)
        {
            Console.Error.WriteLine(ex.Message);
            ShellState.LastExitStatus = ex.ExitStatus;
        }
    }

    //------------------------------------------------------------------------------------------------------

    private static bool ShouldRun(RunCondition condition) => condition switch
    {
        RunCondition.AfterSuccess => ShellState.LastExitStatus == 0,
        RunCondition.AfterFailure => ShellState.LastExitStatus != 0,
        _ => true
    };

    private static int RunPipeline(Pipeline pipeline)
    {
        try
        {
            var commands = pipeline.Commands.Select(Expansion.Expand).ToList();

            if (pipeline.IsPipeline)
                return PipelineRunner.Execute(commands);

            return ProcessRunner.IsExternal(commands[0])
                ? ProcessRunner.Run(commands[0])
                : BuiltinRunner.Run(commands[0]);
        }
        catch (ShellException ex)
        {
            // An expansion error fails this pipeline only, so "|| other" still runs
            Console.Error.WriteLine(ex.Message);
            return ex.ExitStatus;
        }
        catch (Win32Exception ex)
        {
            Console.Error.WriteLine($"Error running external program: {ex.Message}");
            return 126;
        }
    }
}
