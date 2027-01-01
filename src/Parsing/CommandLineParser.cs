using System.Collections.Generic;

/// <summary>Parses command-line input into pipelines of commands with their redirections</summary>
public static class CommandLineParser
{
    private static readonly Dictionary<string, (int Stream, RedirectionMode Mode)> RedirectionOperators = new()
    {
        ["<"] = (0, RedirectionMode.Read),
        ["0<"] = (0, RedirectionMode.Read),
        [">"] = (1, RedirectionMode.Truncate),
        ["1>"] = (1, RedirectionMode.Truncate),
        [">>"] = (1, RedirectionMode.Append),
        ["1>>"] = (1, RedirectionMode.Append),
        ["2>"] = (2, RedirectionMode.Truncate),
        ["2>>"] = (2, RedirectionMode.Append)
    };

    /// <summary>Parses a command line into the pipelines joined by && and ||</summary>
    /// <param name="input">The raw command line input</param>
    /// <returns>The pipelines in order, or an empty list if the input is blank</returns>
    /// <exception cref="ShellException">The input has a syntax error</exception>
    public static List<Pipeline> Parse(string input)
    {
        var pipelines = new List<Pipeline>();
        var tokens = Lexer.Tokenize(input);
        if (tokens.Count == 0)
            return pipelines;

        var commands = new List<ParsedCommand>();
        var condition = RunCondition.Always;
        var position = 0;

        while (true)
        {
            commands.Add(ParseCommand(tokens, ref position));
            var separator = position < tokens.Count ? ((OperatorToken)tokens[position++]).Text : null;

            if (separator == "|")
                continue;

            pipelines.Add(new Pipeline(commands, condition));
            if (separator == null)
                return pipelines;

            commands = new List<ParsedCommand>();
            condition = separator == "&&" ? RunCondition.AfterSuccess : RunCondition.AfterFailure;
        }
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Parses one command, stopping at the next |, && or || or at the end</summary>
    private static ParsedCommand ParseCommand(List<Token> tokens, ref int position)
    {
        var words = new List<Word>();
        var redirections = new List<ParsedRedirection>();

        for (; position < tokens.Count; position++)
        {
            if (tokens[position] is WordToken word)
            {
                words.Add(word.Word);
                continue;
            }

            if (!RedirectionOperators.TryGetValue(((OperatorToken)tokens[position]).Text, out var redirection))
                break;

            // A redirection takes the next word as its file name
            position++;
            if (position >= tokens.Count || tokens[position] is not WordToken target)
                throw Unexpected(tokens, position);

            redirections.Add(new ParsedRedirection(redirection.Stream, redirection.Mode, target.Word));
        }

        if (words.Count == 0 && redirections.Count == 0)
            throw Unexpected(tokens, position);

        return new ParsedCommand(words, redirections);
    }

    private static ShellException Unexpected(List<Token> tokens, int position)
    {
        return ShellException.Syntax(position < tokens.Count
            ? $"unexpected {((OperatorToken)tokens[position]).Text}"
            : "unexpected end of line");
    }
}
