using Novolis.Language.Syntax;
using Novolis.Language.Text;

namespace Novolis.Language.RoboSharp;

/// <summary>Small deterministic lexer for the teaching RoboSharp language.</summary>
public static class RoboSharpLexer
{
    private static readonly HashSet<string> Keywords =
        new(StringComparer.OrdinalIgnoreCase) { "move", "turn", "print" };

    /// <summary>Tokenizes source text into inspectable tokens.</summary>
    public static IReadOnlyList<LanguageToken> Tokenize(SourceText source)
    {
        var tokens = new List<LanguageToken>();
        var text = source.Text;
        var position = 0;
        while (position < text.Length)
            position = ReadToken(source, text, tokens, position);

        tokens.Add(Token(LanguageTokenKind.EndOfFile, string.Empty, text.Length, source));
        return tokens;
    }

    private static int ReadToken(SourceText source, string text, List<LanguageToken> tokens, int position)
    {
        var current = text[position];
        if (char.IsWhiteSpace(current))
            return position + 1;
        if (current == '/' && position + 1 < text.Length && text[position + 1] == '/')
            return ReadComment(source, text, tokens, position);
        if (current == '"')
            return ReadString(source, text, tokens, position);
        if (char.IsDigit(current))
            return ReadNumber(source, text, tokens, position);
        if (char.IsLetter(current) || current == '_')
            return ReadWord(source, text, tokens, position);
        return ReadSymbol(source, text, tokens, position);
    }

    private static int ReadComment(SourceText source, string text, List<LanguageToken> tokens, int start)
    {
        var position = start;
        while (position < text.Length && text[position] is not '\r' and not '\n')
            position++;

        tokens.Add(Token(LanguageTokenKind.Comment, text[start..position], start, source));
        return position;
    }

    private static int ReadString(SourceText source, string text, List<LanguageToken> tokens, int start)
    {
        var position = start + 1;
        while (position < text.Length && text[position] != '"')
            position += text[position] == '\\' && position + 1 < text.Length ? 2 : 1;

        if (position < text.Length)
            position++;

        var raw = text[start..position];
        tokens.Add(Token(LanguageTokenKind.String, raw, start, source, Unquote(raw)));
        return position;
    }

    private static int ReadNumber(SourceText source, string text, List<LanguageToken> tokens, int start)
    {
        var position = start;
        while (position < text.Length && char.IsDigit(text[position]))
            position++;

        var raw = text[start..position];
        tokens.Add(Token(LanguageTokenKind.Number, raw, start, source, int.Parse(raw)));
        return position;
    }

    private static int ReadWord(SourceText source, string text, List<LanguageToken> tokens, int start)
    {
        var position = start + 1;
        while (position < text.Length && (char.IsLetterOrDigit(text[position]) || text[position] == '_'))
            position++;

        var raw = text[start..position];
        tokens.Add(Token(
            Keywords.Contains(raw) ? LanguageTokenKind.Keyword : LanguageTokenKind.Identifier,
            raw,
            start,
            source));
        return position;
    }

    private static int ReadSymbol(SourceText source, string text, List<LanguageToken> tokens, int start)
    {
        var kind = text[start] is '(' or ')' or ',' ? LanguageTokenKind.Punctuation : LanguageTokenKind.Operator;
        tokens.Add(Token(kind, text[start..(start + 1)], start, source));
        return start + 1;
    }

    private static LanguageToken Token(
        LanguageTokenKind kind,
        string text,
        int start,
        SourceText source,
        object? value = null) =>
        new(kind, text, TextLocation.Create(source, start, text.Length), value);

    private static string Unquote(string raw) =>
        raw.Length >= 2 ? raw[1..^1].Replace("\\\"", "\"", StringComparison.Ordinal) : raw;
}
