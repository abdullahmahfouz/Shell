using System.Collections.Generic;

/// <summary>Represents a pipeline of commands connected by pipes</summary>
public class Pipeline
{
    /// <summary>The list of commands in the pipeline, in execution order</summary>
    public List<ParsedCommand> Commands { get; }

    /// <summary>When this pipeline runs, given the status of the one before it</summary>
    public RunCondition Condition { get; }

    /// <summary>Creates a new pipeline with the given commands</summary>
    public Pipeline(List<ParsedCommand> commands, RunCondition condition)
    {
        Commands = commands;
        Condition = condition;
    }

    /// <summary>Returns true if this pipeline has more than one command</summary>
    public bool IsPipeline => Commands.Count > 1;
}

/// <summary>Decides whether a pipeline runs after the previous one</summary>
public enum RunCondition
{
    Always,          // first on the line
    AfterSuccess,    // &&
    AfterFailure     // ||
}
