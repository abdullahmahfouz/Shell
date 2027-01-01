using System.Collections.Generic;

/// <summary>A piece of the command line: either a word or an operator</summary>
public abstract record Token;

/// <summary>An unquoted operator such as | or 2>></summary>
public record OperatorToken(string Text) : Token;

/// <summary>A command name, argument or file name, before expansion</summary>
public record WordToken(Word Word) : Token;

/// <summary>One shell word. It has several parts when it mixes quoting styles or variables, like a"$B"'c'</summary>
public record Word(List<WordPart> Parts);

/// <summary>A run of characters in a word that share the same quoting</summary>
/// <param name="Text">Literal text, or the variable name when IsVariable is set</param>
/// <param name="IsQuoted">True if the part was inside quotes or escaped with a backslash</param>
/// <param name="IsVariable">True for $NAME, ${NAME} and $?</param>
public record WordPart(string Text, bool IsQuoted, bool IsVariable = false);
