using System.Collections.Generic;

/// <summary>A command as typed, before ~ and variables are expanded</summary>
public record ParsedCommand(List<Word> Words, List<ParsedRedirection> Redirections);

/// <summary>A command that is ready to run</summary>
/// <param name="Name">The command name, or empty when the line only has redirections</param>
/// <param name="Args">The arguments, without the command name</param>
/// <param name="Redirections">Redirections in the order they were typed; the last one per stream wins</param>
public record Command(string Name, string[] Args, List<Redirection> Redirections);
