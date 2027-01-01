using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>Replaces ~ and variables in parsed words with their values</summary>
/// <remarks>Runs just before a command does, so that $? and $PWD see the effect of earlier commands</remarks>
public static class Expansion
{
    /// <summary>Expands every word of a command</summary>
    /// <exception cref="ShellException">A redirection does not expand to exactly one file name</exception>
    public static Command Expand(ParsedCommand command)
    {
        var words = command.Words.SelectMany(ExpandWord).ToList();
        var redirections = command.Redirections
            .Select(r => new Redirection(r.Stream, r.Mode, ExpandFileName(r.Target)))
            .ToList();

        return new Command(words.FirstOrDefault(""), words.Skip(1).ToArray(), redirections);
    }

    private static string ExpandFileName(Word word)
    {
        var names = ExpandWord(word);
        if (names.Count != 1)
            throw new ShellException("ambiguous redirect", 1);

        return names[0];
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Expands one word into zero or more arguments</summary>
    /// <remarks>An unquoted variable is split on whitespace, and disappears if it is empty</remarks>
    public static List<string> ExpandWord(Word word)
    {
        var results = new List<string>();
        StringBuilder? current = null;  // null while there is no argument to add

        foreach (var part in ExpandTilde(word.Parts))
        {
            var text = part.IsVariable ? LookUp(part.Text) : part.Text;

            if (part.IsQuoted || !part.IsVariable)
            {
                current ??= new StringBuilder();
                current.Append(text);
                continue;
            }

            foreach (var ch in text)
            {
                if (ch == ' ' || ch == '\t' || ch == '\n')
                {
                    if (current != null)
                        results.Add(current.ToString());
                    current = null;
                }
                else
                {
                    current ??= new StringBuilder();
                    current.Append(ch);
                }
            }
        }

        if (current != null)
            results.Add(current.ToString());

        return results;
    }

    /// <summary>Replaces an unquoted ~ or ~/ at the start of a word with the home directory</summary>
    private static List<WordPart> ExpandTilde(List<WordPart> parts)
    {
        var first = parts[0];
        var isTilde = !first.IsQuoted && !first.IsVariable &&
                      (first.Text.StartsWith("~/") || (first.Text == "~" && parts.Count == 1));
        var home = Environment.GetEnvironmentVariable("HOME");

        if (!isTilde || home == null)
            return parts;

        var expanded = new List<WordPart>(parts);
        expanded[0] = new WordPart(home + first.Text[1..], IsQuoted: true);
        return expanded;
    }

    private static string LookUp(string name)
    {
        return name == "?"
            ? ShellState.LastExitStatus.ToString()
            : Environment.GetEnvironmentVariable(name) ?? "";
    }
}
