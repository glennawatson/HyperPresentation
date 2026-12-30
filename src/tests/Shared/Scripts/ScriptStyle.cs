// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;

namespace HyperPresentation.Testing.Scripts;

/// <summary>
/// Holds a script to the standard the C# analyzers hold the rest of the code to, in the script's own style: every function and
/// every value a module keeps is documented, a function's documentation names each parameter and says what it returns, a number
/// with a meaning has a name, nothing is declared with <c>var</c>, and no line is too long to read.
/// </summary>
internal static partial class ScriptStyle
{
    /// <summary>The longest a line may be, as in the C# code.</summary>
    private const int LongestLine = 200;

    /// <summary>What a documentation comment starts with.</summary>
    private const string DocumentationStart = "/**";

    /// <summary>The word that declares a function.</summary>
    private const string FunctionWord = "function";

    /// <summary>The mark of a function written as an arrow.</summary>
    private const string Arrow = "=>";

    /// <summary>The name the pattern for a parameter's line gives the parameter's name.</summary>
    private const string Parameter = "parameter";

    /// <summary>Finds each place a script breaks the standard.</summary>
    /// <param name="source">The script.</param>
    /// <returns>What is wrong, each with its line, in the order of the lines.</returns>
    internal static List<string> Check(string source)
    {
        var found = new List<(int Line, string Problem)>();
        var lines = source.Split('\n');
        for (var line = 0; line < lines.Length; line++)
        {
            if (lines[line].TrimEnd('\r').Length > LongestLine)
            {
                found.Add((line + 1, $"The line is longer than {LongestLine} characters."));
            }
        }

        var tokens = ScriptTokens.Read(source);
        CheckNumbers(tokens, found);
        CheckVar(tokens, found);
        for (var at = 0; at < tokens.Count; at++)
        {
            CheckDeclaration(tokens, at, found);
            CheckFunction(tokens, at, found);
        }

        found.Sort(static (left, right) => left.Line.CompareTo(right.Line));
        return [.. found.Select(static problem => $"line {problem.Line}: {problem.Problem}")];
    }

    /// <summary>Matches one parameter's line of a documentation comment: its type, its name and what it is.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"@param\s+\{[^}]+\}\s+(?<parameter>[\w$]+)\s+\S")]
    private static partial Regex ParameterLine();

    /// <summary>Matches the line of a documentation comment that says what a function returns: the type and what it is.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"@returns\s+\{[^}]+\}\s+\S")]
    private static partial Regex ReturnsLine();

    /// <summary>Matches a documentation comment that says something before its first tag.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^/\*\*[\s*]*[^\s*@/]")]
    private static partial Regex Described();

    /// <summary>
    /// Finds each number with a meaning that has no name: any number but 0 and 1 outside a constant the module declares. A
    /// constant the module declares is where a number is given its name, and may hold a table of them.
    /// </summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="found">Receives what is wrong.</param>
    private static void CheckNumbers(List<ScriptToken> tokens, List<(int Line, string Problem)> found)
    {
        var naming = false;
        var open = 0;
        foreach (var token in tokens)
        {
            if (token.Depth == 0 && token.IsWord("const"))
            {
                naming = true;
                open = 0;
            }

            open += token.Nesting;
            naming = naming && !EndsNaming(token, open);
            if (!naming && token.Kind == ScriptTokenKind.Number && token.Text is not ("0" or "1"))
            {
                found.Add((token.Line, $"The number {token.Text} has no name; declare it as a constant of the module."));
            }
        }
    }

    /// <summary>Determines whether a piece ends the part of a constant's declaration where numbers are being named.</summary>
    /// <param name="token">The piece.</param>
    /// <param name="open">How many brackets, braces and parentheses the declaration has open after the piece.</param>
    /// <returns>
    /// <see langword="true"/> at the semicolon that ends the declaration, and at the start of a function kept in the constant:
    /// that is code, not a table of names, so its numbers need names as any other's do.
    /// </returns>
    private static bool EndsNaming(ScriptToken token, int open) =>
        (open == 0 && token.IsMark(";")) || token.IsMark(Arrow) || token.IsWord(FunctionWord);

    /// <summary>Finds each value declared with <c>var</c>, which leaks out of the block it is declared in.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="found">Receives what is wrong.</param>
    private static void CheckVar(List<ScriptToken> tokens, List<(int Line, string Problem)> found)
    {
        foreach (var token in tokens)
        {
            if (token.IsWord("var"))
            {
                found.Add((token.Line, "Declare with const or let, never var."));
            }
        }
    }

    /// <summary>Checks that a value the module keeps is documented.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="at">The place of a piece, which is checked when it declares a value at the module's level.</param>
    /// <param name="found">Receives what is wrong.</param>
    private static void CheckDeclaration(List<ScriptToken> tokens, int at, List<(int Line, string Problem)> found)
    {
        var token = tokens[at];
        if (token.Depth != 0 || !(token.IsWord("const") || token.IsWord("let")) || at + 1 >= tokens.Count)
        {
            return;
        }

        if (Documentation(tokens, at) is not { } comment || !Described().IsMatch(comment))
        {
            found.Add((token.Line, $"The module's '{tokens[at + 1].Text}' has no documentation comment (/** ... */) that says what it is."));
        }
    }

    /// <summary>Checks that a function is documented, with each parameter named in order and what it returns said.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="at">The place of a piece, which is checked when it declares a named function.</param>
    /// <param name="found">Receives what is wrong.</param>
    private static void CheckFunction(List<ScriptToken> tokens, int at, List<(int Line, string Problem)> found)
    {
        if (!DeclaresFunction(tokens, at))
        {
            return;
        }

        var function = tokens[at + 1].Text;
        var line = tokens[at].Line;
        if (Documentation(tokens, at) is not { } comment || !Described().IsMatch(comment))
        {
            found.Add((line, $"The function '{function}' has no documentation comment (/** ... */) that says what it does."));
            return;
        }

        var close = Matching(tokens, at + 1 + 1);
        var taken = string.Join(", ", Parameters(tokens, at + 1 + 1, close));
        var documented = string.Join(", ", ParameterLine().Matches(comment).Select(static match => match.Groups[Parameter].Value));
        if (taken != documented)
        {
            found.Add((line, $"The function '{function}' takes ({taken}) but documents ({documented}) with @param {{type}} name text."));
        }

        // An async function always gives a promise back, as a method that returns a task does, so it always says what the promise is.
        var returns = (at > 0 && tokens[at - 1].IsWord("async")) || Returns(tokens, close + 1);
        if (returns == ReturnsLine().IsMatch(comment))
        {
            return;
        }

        var problem = returns ? "returns a value its documentation does not tell of with @returns {type} text" : "documents a return and returns nothing";
        found.Add((line, $"The function '{function}' {problem}."));
    }

    /// <summary>Determines whether a piece declares a named function: the word, a name and an opening parenthesis.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="at">The place of the piece.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool DeclaresFunction(List<ScriptToken> tokens, int at) =>
        at + 1 + 1 < tokens.Count && tokens[at].IsWord(FunctionWord) && tokens[at + 1].Kind == ScriptTokenKind.Word && tokens[at + 1 + 1].IsMark("(");

    /// <summary>Gets the documentation comment that stands directly before a declaration, before any <c>export</c>, <c>async</c> or <c>default</c>.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="at">The place of the declaring word.</param>
    /// <returns>The comment, or <see langword="null"/> when there is none.</returns>
    private static string? Documentation(List<ScriptToken> tokens, int at)
    {
        var before = at - 1;
        while (before >= 0 && tokens[before].Kind == ScriptTokenKind.Word && tokens[before].Text is "export" or "async" or "default")
        {
            before--;
        }

        return before >= 0 && tokens[before].Kind == ScriptTokenKind.Comment && tokens[before].Text.StartsWith(DocumentationStart, StringComparison.Ordinal)
            ? tokens[before].Text
            : null;
    }

    /// <summary>Finds the mark that closes an opening bracket, brace or parenthesis.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="open">The place of the opening mark.</param>
    /// <returns>The place of the closing mark, or of the last piece when the script ends first.</returns>
    private static int Matching(List<ScriptToken> tokens, int open)
    {
        var depth = 0;
        for (var at = open; at < tokens.Count; at++)
        {
            depth += tokens[at].Nesting;
            if (depth == 0)
            {
                return at;
            }
        }

        return tokens.Count - 1;
    }

    /// <summary>Lists the names of a function's parameters: the first word of each, which leaves out what it is when not given.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="open">The place of the parenthesis that opens the list.</param>
    /// <param name="close">The place of the parenthesis that closes it.</param>
    /// <returns>The names, in order.</returns>
    private static List<string> Parameters(List<ScriptToken> tokens, int open, int close)
    {
        var names = new List<string>();
        var depth = 0;
        var named = false;
        for (var at = open + 1; at < close; at++)
        {
            var token = tokens[at];
            depth += token.Nesting;
            if (depth != 0)
            {
                continue;
            }

            if (token.IsMark(","))
            {
                named = false;
            }
            else if (!named && token.Kind == ScriptTokenKind.Word)
            {
                names.Add(token.Text);
                named = true;
            }
        }

        return names;
    }

    /// <summary>Determines whether a function returns a value, leaving out what the functions written inside it return.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="open">The place of the brace that opens the function's body.</param>
    /// <returns><see langword="true"/> when a <c>return</c> of the function itself gives a value.</returns>
    private static bool Returns(List<ScriptToken> tokens, int open)
    {
        var close = Matching(tokens, open);
        var at = open + 1;
        while (at < close)
        {
            if (tokens[at].IsWord("return") && !tokens[at + 1].IsMark(";"))
            {
                return true;
            }

            at = InnerEnd(tokens, at, close) + 1;
        }

        return false;
    }

    /// <summary>Gets the place a function written inside another ends, when one starts at a place, so its own returns are passed over.</summary>
    /// <param name="tokens">The script's pieces.</param>
    /// <param name="at">The place.</param>
    /// <param name="close">The place the outer function ends.</param>
    /// <returns>The place of the inner function's closing brace, or the place given when no inner function with a body starts there.</returns>
    private static int InnerEnd(List<ScriptToken> tokens, int at, int close)
    {
        if (tokens[at].IsMark(Arrow))
        {
            return tokens[at + 1].IsMark("{") ? Matching(tokens, at + 1) : at;
        }

        if (!tokens[at].IsWord(FunctionWord))
        {
            return at;
        }

        var body = at;
        while (body < close && !tokens[body].IsMark("("))
        {
            body++;
        }

        return Matching(tokens, Matching(tokens, body) + 1);
    }
}
