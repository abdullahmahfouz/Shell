using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Splits a command line into words and operators, remembering which text was quoted</summary>
public class Lexer
{
    // Longest first, so that ">>" is not read as two ">"
    private static readonly string[] Operators =
    {
        "1>>", "2>>", "0<", "1>", "2>", ">>", "&&", "||", "<", ">", "|"
    };

    private readonly string input;
    private readonly List<Token> tokens = new List<Token>();
    private List<WordPart>? currentWord;  // null while between words
    private int position;

    private Lexer(string input)
    {
        this.input = input;
    }

    /// <summary>Splits a command line into tokens</summary>
    /// <param name="input">The raw command line input</param>
    /// <returns>The words and operators in the order they were typed</returns>
    public static List<Token> Tokenize(string input) => new Lexer(input).ReadTokens();

    //------------------------------------------------------------------------------------------------------

    private List<Token> ReadTokens()
    {
        while (position < input.Length)
        {
            var ch = input[position];

            if (ch == ' ' || ch == '\t')
            {
                EndWord();
                position++;
            }
            else if (FindOperator() is string op)
            {
                ReadOperator(op);
            }
            else if (ch == '\'')
            {
                ReadSingleQuotes();
            }
            else if (ch == '"')
            {
                ReadDoubleQuotes();
            }
            else if (ch == '$')
            {
                ReadVariable(isQuoted: false);
            }
            else if (ch == '\\' && position + 1 < input.Length)
            {
                // Backslash outside quotes makes the next character literal
                AddText(input[position + 1], isQuoted: true);
                position += 2;
            }
            else
            {
                AddText(ch, isQuoted: false);
                position++;
            }
        }

        EndWord();
        return tokens;
    }

    /// <summary>Returns the operator at the current position, if there is one</summary>
    private string? FindOperator()
    {
        // A digit only belongs to the operator at the start of a word: "echo a2>f" prints "a2"
        return Operators.FirstOrDefault(op =>
            string.CompareOrdinal(input, position, op, 0, op.Length) == 0 &&
            (currentWord == null || !char.IsDigit(op[0])));
    }

    private void ReadOperator(string op)
    {
        EndWord();
        tokens.Add(new OperatorToken(op));
        position += op.Length;

        // Without this check, "2>&1" would quietly create a file named "&1"
        var isRedirection = op[^1] == '>' || op[^1] == '<';
        if (isRedirection && position < input.Length && input[position] == '&')
            throw ShellException.Syntax($"{op}& is not supported");
    }

    //------------------------------------------------------------------------------------------------------

    /// <summary>Reads '...', where every character is literal</summary>
    private void ReadSingleQuotes()
    {
        StartQuotes();
        position++;

        while (position < input.Length && input[position] != '\'')
        {
            AddText(input[position], isQuoted: true);
            position++;
        }

        position++;  // Skip closing quote
    }

    /// <summary>Reads "...", where variables and a few backslash escapes still work</summary>
    private void ReadDoubleQuotes()
    {
        StartQuotes();
        position++;

        while (position < input.Length && input[position] != '"')
        {
            var ch = input[position];

            if (ch == '$')
            {
                ReadVariable(isQuoted: true);
            }
            else if (ch == '\\' && position + 1 < input.Length && "\"\\$`".Contains(input[position + 1]))
            {
                AddText(input[position + 1], isQuoted: true);
                position += 2;
            }
            else
            {
                AddText(ch, isQuoted: true);
                position++;
            }
        }

        position++;  // Skip closing quote
    }

    /// <summary>Reads $NAME, ${NAME} or $?. Any other $ is literal text</summary>
    private void ReadVariable(bool isQuoted)
    {
        position++;  // Skip $

        string name;
        if (position < input.Length && input[position] == '{')
        {
            var end = input.IndexOf('}', position);
            name = end < 0 ? "" : input[(position + 1)..end];

            if (name.Length == 0 || NameLengthAt(position + 1) != name.Length)
                throw ShellException.Syntax("bad substitution");

            position = end + 1;
        }
        else
        {
            name = input.Substring(position, NameLengthAt(position));
            position += name.Length;
        }

        if (name.Length == 0)
        {
            AddText('$', isQuoted);
            return;
        }

        StartWord();
        currentWord!.Add(new WordPart(name, isQuoted, IsVariable: true));
    }

    /// <summary>Returns the length of the variable name at an index, or 0 if there is none</summary>
    private int NameLengthAt(int start)
    {
        if (start < input.Length && input[start] == '?')
            return 1;

        var end = start;
        while (end < input.Length &&
               (input[end] == '_' || char.IsAsciiLetter(input[end]) || (end > start && char.IsAsciiDigit(input[end]))))
        {
            end++;
        }

        return end - start;
    }

    //------------------------------------------------------------------------------------------------------

    private void StartWord() => currentWord ??= new List<WordPart>();

    private void EndWord()
    {
        if (currentWord != null)
        {
            tokens.Add(new WordToken(new Word(currentWord)));
            currentWord = null;
        }
    }

    /// <summary>Records that quotes were opened, so that '' still counts as an (empty) argument</summary>
    private void StartQuotes()
    {
        StartWord();
        currentWord!.Add(new WordPart("", IsQuoted: true));
    }

    /// <summary>Adds a literal character to the current word, extending the last part when it matches</summary>
    private void AddText(char ch, bool isQuoted)
    {
        StartWord();

        var last = currentWord!.LastOrDefault();
        if (last != null && !last.IsVariable && last.IsQuoted == isQuoted)
        {
            currentWord![^1] = last with { Text = last.Text + ch };
        }
        else
        {
            currentWord!.Add(new WordPart(ch.ToString(), isQuoted));
        }
    }
}
