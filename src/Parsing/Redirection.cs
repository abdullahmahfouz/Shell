/// <summary>How the file of a redirection is opened</summary>
public enum RedirectionMode
{
    Read,      // <
    Truncate,  // >
    Append     // >>
}

/// <summary>A redirection of one stream (0 stdin, 1 stdout, 2 stderr) to or from a file</summary>
public record Redirection(int Stream, RedirectionMode Mode, string Path);

/// <summary>A redirection as typed, whose file name may still contain variables</summary>
public record ParsedRedirection(int Stream, RedirectionMode Mode, Word Target);
